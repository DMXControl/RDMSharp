using RDMSharp.Metadata;
using RDMSharp.PayloadObject;
using RDMSharp.RDM.Device.Module;
using System.Reflection;
using static RDMSharpTests.RDM.Devices.Modules.TestFileTransferResponder;

namespace RDMSharpTests.RDM.Devices.Modules;

/// <summary>
/// Requirements of E1.37-4 the <see cref="FileTransferModule"/> of a generated device once did not meet.
/// </summary>
public class TestFileTransferKnownBugs
{
    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        await MetadataFactory.AwaitInitialize();
    }

    /// <summary>
    /// E1.37-4 8.8: out of range values in FTC_INITIATE are answered with ACK and a ResponseStatus, never with NR_DATA_OUT_OF_RANGE;
    /// a SessionID outside 0x01 - 0xFE (Section 11.1) is FTC_RS_SESSIONID_MISMATCH.
    /// </summary>
    [Test]
    public async Task TestSetInitiate_SessionIdOutOfRange_IsAResponseStatus()
    {
        using var r = await CreateResponder(0x7B6B);
        byte[] file = Enumerable.Range(0, 50).Select(i => (byte)i).ToArray();
        // SessionID 0 and 0xFF are outside the define: the parser would not build them, so the byte (and the PacketCRC) is set here
        using (Assert.EnterMultipleScope())
        {
            Assert.That(sendRaw<FtcInitiateResponse>(r, ERDM_Command.SET_COMMAND, ERDM_Parameter.FTC_INITIATE, withSessionId(file, 0)).ResponseStatus,
                Is.EqualTo(ERDM_FtcResponseStatus.SESSIONID_MISMATCH));
            Assert.That(sendRaw<FtcInitiateResponse>(r, ERDM_Command.SET_COMMAND, ERDM_Parameter.FTC_INITIATE, withSessionId(file, AbstractFileTransferModule.SessionIdAll)).ResponseStatus,
                Is.EqualTo(ERDM_FtcResponseStatus.SESSIONID_MISMATCH));
        }
    }

    /// <summary>
    /// E1.37-4 8.5: the session is cancelled when no FTC Parameter Message at all was received for 10 minutes; any FTC message
    /// (e.g. GET:FTC_INITIATE) restarts the time, not only the messages of the session.
    /// </summary>
    [Test]
    public async Task TestFailsafe_AnyFtcMessageRestartsTheTime()
    {
        using var r = await CreateResponder(0x7B6C);
        byte[] file = new byte[] { 1, 2, 3, 4 };
        Assert.That(setInitiate(r, initiate(0x0B, 1, file)).ResponseStatus, Is.EqualTo(ERDM_FtcResponseStatus.INITOK_UL));

        SetSessionLastActivity(r.Module, DateTime.UtcNow - TimeSpan.FromMinutes(9));
        var running = send<FtcInitiateResponse>(r, ERDM_Command.GET_COMMAND, ERDM_Parameter.FTC_INITIATE, new FtcInitiateGetRequest(0, 0, 1, 0, false, false));
        Assert.That(running.SessionId, Is.EqualTo(0x0B));
        Assert.That(lastActivity(r.Module), Is.GreaterThan(DateTime.UtcNow - TimeSpan.FromMinutes(1)), "the GET:FTC_INITIATE restarted the 10 minutes");
    }

    private static DateTime lastActivity(AbstractFileTransferModule module)
    {
        var session = typeof(AbstractFileTransferModule).GetField("session", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(module);
        Assert.That(session, Is.Not.Null, "a session is open");
        return (DateTime)session!.GetType().GetField("LastActivity", BindingFlags.Instance | BindingFlags.Public)!.GetValue(session)!;
    }
}
