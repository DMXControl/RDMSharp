using Microsoft.Extensions.Logging;
using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace RDMSharp;

public class AsyncRDMRequestHelper : IDisposable
{
    private static readonly ILogger Logger = Logging.CreateLogger<AsyncRDMRequestHelper>();
    private static readonly Random random = new Random();
    private readonly ConcurrentDictionary<int, AsyncBufferBag> buffer = new ConcurrentDictionary<int, AsyncBufferBag>();
    private readonly Func<RDMMessage, Task> _sendMethode;
    private CancellationTokenSource _cts;
    public bool IsDisposing, IsDisposed;
    public AsyncRDMRequestHelper(Func<RDMMessage, Task> sendMethode)
    {
        _cts = new CancellationTokenSource();
        _sendMethode = sendMethode;
    }

    public void Dispose()
    {
        if (this.IsDisposing || this.IsDisposed)
            return;
        this.IsDisposing = true;
        _cts.Cancel();
        buffer.Clear();
        _cts.Dispose();
        this.IsDisposed = true;
        this.IsDisposing = false;
    }

    public bool ReceiveMessage(RDMMessage rdmMessage)
    {
        if (this.IsDisposing || this.IsDisposed)
            return false;

        if (rdmMessage.Command == ERDM_Command.DISCOVERY_COMMAND_RESPONSE)
        {
            // Discovery responses carry no Transaction Number to match them with.
            // Only an open discovery request (no response yet) with the same parameter can take it,
            // a directed request (e.g. DISC_MUTE to one UID) only the response of that UID.
            // This prevents a late response from being taken for a newer request or replacing an earlier response.
            var o = buffer.FirstOrDefault(b =>
                b.Value.Response == null
                && b.Value.Request.Command == ERDM_Command.DISCOVERY_COMMAND
                && b.Value.Request.Parameter == rdmMessage.Parameter
                && (b.Value.Request.DestUID.IsBroadcast || b.Value.Request.DestUID == rdmMessage.SourceUID));
            if (o.Value == null)
                return false;

            updateBag(o.Value, rdmMessage);
            return true;
        }
        //By Key
        var key = generateKey(rdmMessage);
        if (buffer.TryGetValue(key, out AsyncBufferBag bag))
            if (checkNonQueued(bag.Request, rdmMessage))
            {
                updateBag(bag, rdmMessage);
                return true;
            }

        //None Queued Parameters
        var obj = buffer.Where(b => b.Value.Request.Parameter != ERDM_Parameter.QUEUED_MESSAGE).FirstOrDefault(b => b.Value.Response == null && checkNonQueued(b.Value.Request, rdmMessage));
        if (obj.Value != null)
        {
            updateBag(obj.Value, rdmMessage);
            return true;
        }
        //Queued Parameters
        obj = buffer.Where(b => b.Value.Request.Parameter == ERDM_Parameter.QUEUED_MESSAGE).FirstOrDefault(b => b.Value.Response == null && checkQueued(b.Value.Request, rdmMessage));
        if (obj.Value != null)
        {
            updateBag(obj.Value, rdmMessage);
            return true;
        }

        void updateBag(AsyncBufferBag bag, RDMMessage response)
        {
            bag.SetResponse(response);
            buffer.AddOrUpdate(bag.Key, bag, (key, oldValue) => bag);
        }
        return false;

        bool checkNonQueued(RDMMessage request, RDMMessage response)
        {
            if (request.Parameter != response.Parameter)
                return false;
            if (request.TransactionCounter != response.TransactionCounter)
                return false;
            if (request.SubDevice != response.SubDevice)
                return false;
            if (request.SourceUID != response.DestUID)
                return false;
            if (request.DestUID != response.SourceUID)
                return false;
            if ((request.Command | ERDM_Command.RESPONSE) != response.Command)
                return false;

            return true;
        }
        bool checkQueued(RDMMessage request, RDMMessage response)
        {
            if (request.TransactionCounter != response.TransactionCounter)
                return false;
            if (request.SubDevice != response.SubDevice)
                return false;
            if (request.SourceUID != response.DestUID)
                return false;
            if (request.DestUID != response.SourceUID)
                return false;

            return true;
        }
    }


    /// <summary>
    /// The transport knows that <paramref name="request"/> gets no answer (e.g. a gateway sent it back because the device was silent):
    /// the open request ends as timed out now, not after <see cref="GlobalTimers.RequestTimeout"/>.
    /// </summary>
    /// <returns><c>true</c> when an open request was ended.</returns>
    public bool NoAnswer(RDMMessage request)
    {
        if (this.IsDisposing || this.IsDisposed)
            return false;
        var open = buffer.Values.FirstOrDefault(b => b.Response == null
            && b.Request.Command == request.Command
            && b.Request.Parameter == request.Parameter
            && b.Request.TransactionCounter == request.TransactionCounter
            && b.Request.SubDevice == request.SubDevice
            && b.Request.SourceUID == request.SourceUID
            && b.Request.DestUID == request.DestUID);
        if (open == null)
            return false;
        open.SetNoAnswer();
        return true;
    }

    public async Task<RequestResult> RequestMessage(RDMMessage request, bool setTransactionCounter = true)
    {
        // the entry of the request leaves the buffer on every way out (also a timeout): a stale entry would take
        // the response of a later request with the same key (the transaction counter repeats after 256 requests)
        int? bufferKey = null;
        try
        {
            if (setTransactionCounter)
                request.TransactionCounter = RDMSharp.Instance.getTransactionCounter(request.DestUID);
            int key = generateKey(request);
            if (request.SubDevice.IsBroadcast)
            {
                Logger?.LogTrace($"Send Subdevice-Broadcast Request: {request?.ToString()}");
                await _sendMethode.Invoke(request);
                return new RequestResult(request, null, TimeSpan.Zero); // Broadcasts are not expected to return a response.
            }
            if (!buffer.TryAdd(key, new AsyncBufferBag(key, request)))
            {
                key += random.Next();
                buffer.TryAdd(key, new AsyncBufferBag(key, request));
            }
            bufferKey = key;
            RDMMessage response = null;
            Logger?.LogTrace($"Send Request: {request?.ToString()}");
            await _sendMethode.Invoke(request);
            // The timeout is measured in time, not in loop iterations: Task.Delay(5) takes ~15.6 ms on Windows,
            // but ~5 ms on Linux, so a fixed number of iterations was a different timeout on every platform.
            Stopwatch stopwatch = Stopwatch.StartNew();
            long nextRetry = GlobalTimers.Instance.RequestRetryInterval;
            int count = 0;
            do
            {
                if (this.IsDisposing || this.IsDisposed)
                    return new RequestResult(request, disposing: true);

                buffer.TryGetValue(key, out AsyncBufferBag bag);
                response = bag?.Response;
                if (response != null)
                    break;
                if (bag != null && bag.NoAnswer)
                {
                    buffer.TryRemove(key, out _);
                    Logger?.LogTrace($"No Answer Request: {request?.ToString()} ElapsedTime: {bag.ElapsedTime}");
                    return new RequestResult(request, timeout: true);
                }
                if (request.Command != ERDM_Command.DISCOVERY_COMMAND)
                    await Task.Delay(5, _cts.Token);
                else
                    await Task.Delay(GlobalTimers.Instance.DiscoveryTimeout, _cts.Token);
                if (request.Command == ERDM_Command.NONE)
                {
                    throw new Exception("Command is not set");
                }
                count++;
                if (request.Command != ERDM_Command.DISCOVERY_COMMAND && stopwatch.ElapsedMilliseconds >= nextRetry)
                {
                    nextRetry += GlobalTimers.Instance.RequestRetryInterval;
                    await Task.Delay(TimeSpan.FromTicks(random.Next(33, 777)), _cts.Token);
                    Logger?.LogTrace($"Retry Request: {request?.ToString()} ElapsedTime: {bag?.ElapsedTime}");
                    await _sendMethode.Invoke(request);
                    await Task.Delay(TimeSpan.FromTicks(random.Next(33, 777)), _cts.Token);
                }
                if (count > 3 && request.Command == ERDM_Command.DISCOVERY_COMMAND)
                {
                    Logger?.LogTrace($"Discovery request exceeded timeout");
                    break;
                }

                if (stopwatch.ElapsedMilliseconds >= GlobalTimers.Instance.RequestTimeout)
                {
                    Logger?.LogTrace($"Timeout Request: {request?.ToString()} ElapsedTime: {bag?.ElapsedTime}");
                    return new RequestResult(request, timeout: true);
                }
            }
            while (response == null);
            buffer.TryRemove(key, out AsyncBufferBag bag2);
            response = bag2.Response;
            var result = new RequestResult(request, response, bag2.ElapsedTime);
            Logger?.LogTrace($"Successful Request: {request?.ToString()} Response: {response?.ToString()} ElapsedTime: {bag2?.ElapsedTime}");
            return result;
        }
        catch (OperationCanceledException) when (this.IsDisposing || this.IsDisposed)
        {
            // Dispose cancels the waiting, that is no error of the request
            return new RequestResult(request, disposing: true);
        }
        catch (TimeoutException)
        {
            Logger?.LogInformation($"Timeout Exception Request: {request}");
            return new RequestResult(request, timeout: true);
        }
        catch (Exception ex)
        {
            Logger?.LogError(ex);
        }
        finally
        {
            if (bufferKey is int k)
                buffer.TryRemove(k, out _);
        }
        return new RequestResult(request);
    }
    private int generateKey(RDMMessage request)
    {
        var command = (ERDM_Command)((byte)request.Command & ~(byte)ERDM_Command.RESPONSE);
        if (command == ERDM_Command.DISCOVERY_COMMAND)
            return random.Next();

        int key = (request.SourceUID.GetHashCode() + request.DestUID.GetHashCode()) * 111111111
            + (9 + request.SubDevice.GetHashCode()) * 45123
            + (123 + request.TransactionCounter.GetHashCode()) * 931
            + request.Parameter.GetHashCode() * 67
            + command.GetHashCode() * 7;
        return key;
    }

    private class AsyncBufferBag
    {
        public readonly int Key;

        public readonly RDMMessage Request;
        public readonly DateTime RequestTimestamp;

        public RDMMessage Response { get; private set; }
        public DateTime? ResponseTimestamp { get; private set; }
        public volatile bool NoAnswer;
        public void SetNoAnswer() => NoAnswer = true;

        private TimeSpan? elapsedTime;
        public TimeSpan ElapsedTime
        {
            get
            {
                if (elapsedTime.HasValue)
                    return elapsedTime.Value;

                return DateTime.UtcNow - RequestTimestamp; ;
            }
            private set
            {
                elapsedTime = value;
            }
        }

        public AsyncBufferBag(int key, RDMMessage request)
        {
            Request = request;
            Response = null;
            Key = key;
            RequestTimestamp = DateTime.UtcNow;
        }
        public void SetResponse(RDMMessage response)
        {
            Response = response;
            ResponseTimestamp = DateTime.UtcNow;
            ElapsedTime = ResponseTimestamp.Value - RequestTimestamp;
        }
    }
}