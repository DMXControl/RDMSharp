using RDMSharp.Extensions;
using RDMSharp.Extensions.ModulesExtension;
using RDMSharp.Metadata;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;
using System.Collections.Concurrent;

namespace RDMSharpTests.RDM.Devices.Modules;

/// <summary>
/// A module can do something when it is created (set the real time clock, read a menu of the device): a remote device creates each
/// module type once. Before, a device of a model that was initialized already got its modules when the model was known and again in
/// its own initialization, which threw the first ones away (they kept working).
/// </summary>
public class TestModulesCreatedOnce
{
    private const ushort MANUFACTURER = 0x7E71; // a manufacturer of its own: only this test adds the counting module

    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        await MetadataFactory.AwaitInitialize();
        ExtensionsManager.Instance.RegisterModulesExtension(new CountingModulesExtension());
    }

    [Test]
    public async Task TheSecondDeviceOfAnInitializedModel()
    {
        var uids = new[] { new UID(MANUFACTURER, 0x1001), new UID(MANUFACTURER, 0x1002) };
        var generated = uids.Select(uid => new MockGeneratedDevice1(uid)).ToArray();
        try
        {
            // the first one initializes the model, the second one finds it initialized
            using var first = new MockDevice(uids[0]);
            await Wait.UntilAsync(() => first.IsInitialized && first.AllDataPulled, timeout: 20000);
            using var second = new MockDevice(uids[1]);
            await Wait.UntilAsync(() => second.IsInitialized && second.AllDataPulled, timeout: 20000);
            await Task.Delay(300);

            foreach (var device in new[] { first, second })
            {
                Assert.That(CountingModule.Created(device.UID), Is.EqualTo(1), $"created for {device.UID}");
                var module = device.Modules.OfType<CountingModule>().Single();
                Assert.That(module.IsDisposed, Is.False);
            }
        }
        finally
        {
            foreach (var device in generated)
                device.Dispose();
        }
    }

    [Test]
    public async Task DevicesOfOneModelAtOnce()
    {
        var uids = Enumerable.Range(0x2001, 6).Select(id => new UID(MANUFACTURER, (uint)id)).ToArray();
        var generated = uids.Select(uid => new MockGeneratedDevice1(uid)).ToArray();
        var remotes = new List<MockDevice>();
        try
        {
            remotes.AddRange(uids.Select(uid => new MockDevice(uid)));
            await Wait.UntilAsync(() => remotes.All(r => r.IsInitialized && r.AllDataPulled), timeout: 30000);
            await Task.Delay(300);
            foreach (var device in remotes)
            {
                Assert.That(CountingModule.Created(device.UID), Is.EqualTo(1), $"created for {device.UID}");
                Assert.That(device.Modules.OfType<CountingModule>().Count(), Is.EqualTo(1));
            }
        }
        finally
        {
            foreach (var device in remotes)
                device.Dispose();
            foreach (var device in generated)
                device.Dispose();
        }
    }

    private sealed class CountingModulesExtension : AbstractModulesExtension
    {
        public override string Key => "TestCountingModulesExtension";
        public override EManufacturer Manufacturer => (EManufacturer)MANUFACTURER;
        public override bool TryGetModules(ERDM_Parameter[] parameters, ushort deviceModelId, uint softwareVersionId, out IReadOnlyCollection<Type> modules)
        {
            modules = new[] { typeof(CountingModule) };
            return true;
        }
    }

    /// <summary>Counts how often it is created per device, like a module that sends something when it is created.</summary>
    public sealed class CountingModule : AbstractParameterIDModule
    {
        private static readonly ConcurrentDictionary<UID, int> created = new();
        public static int Created(UID uid) => created.TryGetValue(uid, out int count) ? count : 0;

        public override string DisplayName => "Counting";

        public CountingModule(AbstractRemoteRDMDevice remoteDevice) : base(remoteDevice, "Counting", ERDM_Parameter.IDENTIFY_DEVICE)
        {
            created.AddOrUpdate(remoteDevice.UID, 1, (_, n) => n + 1);
        }
    }
}
