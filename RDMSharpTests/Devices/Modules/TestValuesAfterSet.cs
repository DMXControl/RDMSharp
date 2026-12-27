using RDMSharp.Metadata;
using RDMSharp.RDM.Device.Module;
using RDMSharpTests.Devices.Mock;
using System.Collections.Concurrent;
using System.ComponentModel;

namespace RDMSharpTests.RDM.Devices.Modules;

/// <summary>
/// After a SET of a remote device the new value is there at once and told (the tables of a controller follow the events): the module
/// raises its property, the cache its parameter, and DEVICE_INFO (address, personality, footprint) is read again.
/// The cache stores a value before it tells it, so the events are awaited too. They come from other threads, hence the queues.
/// </summary>
public class TestValuesAfterSet
{
    private static readonly UID DEVICE_UID = new UID(123, 777);

    [OneTimeSetUp]
    public async Task OneTimeSetup()
    {
        await MetadataFactory.AwaitInitialize();
    }

    private static async Task<(MockGeneratedDevice1 Generated, MockDevice Remote)> devices(UID uid)
    {
        var generated = new MockGeneratedDevice1(uid);
        var remote = new MockDevice(uid);
        await Wait.UntilAsync(() => remote.IsInitialized);
        return (generated, remote);
    }

    [Test]
    public async Task TestStartAddressIsToldAndInDeviceInfo()
    {
        var (generated, remote) = await devices(new UID(123, 771));
        using var g = generated;
        using var r = remote;
        var module = remote.Modules.OfType<DMX_StartAddressModule>().Single();
        var told = new ConcurrentQueue<string?>();
        ((INotifyPropertyChanged)module).PropertyChanged += (_, e) => told.Enqueue(e.PropertyName);
        var parameters = new ConcurrentQueue<ERDM_Parameter>();
        remote.ParameterValueChanged += (_, e) => parameters.Enqueue(e.Parameter);

        Assert.That(await module.SetDMXAddress(222), Is.True);
        Assert.That(module.DMXAddress, Is.EqualTo(222), "the cache has the value at once");
        await Wait.UntilAsync(() => told.Contains(nameof(DMX_StartAddressModule.DMXAddress)) && parameters.Contains(ERDM_Parameter.DMX_START_ADDRESS));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(told, Does.Contain(nameof(DMX_StartAddressModule.DMXAddress)));
            Assert.That(parameters, Does.Contain(ERDM_Parameter.DMX_START_ADDRESS));
        }
        await Wait.UntilAsync(() => remote.DeviceInfo.Dmx512StartAddress == 222 && parameters.Contains(ERDM_Parameter.DEVICE_INFO));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(remote.DeviceInfo.Dmx512StartAddress, Is.EqualTo(222), "DEVICE_INFO is read again");
            Assert.That(parameters, Does.Contain(ERDM_Parameter.DEVICE_INFO), "DEVICE_INFO read again is told");
        }
    }

    [Test]
    public async Task TestPersonalityIsToldAndInDeviceInfo()
    {
        var (generated, remote) = await devices(new UID(123, 772));
        using var g = generated;
        using var r = remote;
        var module = remote.Modules.OfType<DMX_PersonalityModule>().Single();
        var told = new ConcurrentQueue<string?>();
        ((INotifyPropertyChanged)module).PropertyChanged += (_, e) => told.Enqueue(e.PropertyName);

        Assert.That(await module.SetPersonality(2), Is.True);
        await Wait.UntilAsync(() => remote.DeviceInfo.Dmx512CurrentPersonality == 2 && remote.DeviceInfo.Dmx512Footprint == 8
            && module.CurrentPersonalityId == 2 && !told.IsEmpty);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(remote.DeviceInfo.Dmx512CurrentPersonality, Is.EqualTo(2), "DEVICE_INFO is read again");
            Assert.That(remote.DeviceInfo.Dmx512Footprint, Is.EqualTo(8));
            Assert.That(module.CurrentPersonalityId, Is.EqualTo(2));
            Assert.That(told, Is.Not.Empty, "the module tells the new personality");
        }
    }

    [Test]
    public async Task TestLabelIsTold()
    {
        var (generated, remote) = await devices(new UID(123, 773));
        using var g = generated;
        using var r = remote;
        var module = remote.Modules.OfType<DeviceLabelModule>().Single();
        var told = new ConcurrentQueue<string?>();
        ((INotifyPropertyChanged)module).PropertyChanged += (_, e) => told.Enqueue(e.PropertyName);

        Assert.That(await module.SetDeviceLabel("101"), Is.True);
        Assert.That(module.DeviceLabel, Is.EqualTo("101"));
        await Wait.UntilAsync(() => !told.IsEmpty);
        Assert.That(told, Is.Not.Empty);
    }
}
