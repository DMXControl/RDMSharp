using RDMSharp.Metadata;
using RDMSharpTests.Devices.Mock;

namespace RDMSharpTests.RDM.Devices;

/// <summary>One value of a device read alone gives the same as the value among all of them (the device model first, then the device).</summary>
public class TestTryGetParameterValue
{
    private static readonly UID DEVICE_UID = new UID(0x7A11, 0x0611);

    [OneTimeSetUp]
    public async Task OneTimeSetup() => await MetadataFactory.AwaitInitialize();

    [Test, MaxTime(90000)]
    public async Task TestOneValueIsTheValueAmongAll()
    {
        using var generated = new MockGeneratedDevice1(DEVICE_UID);
        using var remote = new MockDevice(DEVICE_UID);
        await Wait.UntilAsync(() => remote.AllDataPulled);

        var all = remote.GetAllParameterValues();
        Assert.That(all, Is.Not.Empty);
        using (Assert.EnterMultipleScope())
        {
            foreach (var pair in all)
            {
                Assert.That(remote.TryGetParameterValue(pair.Key, out object value), Is.True, pair.Key.ToString());
                Assert.That(value, Is.SameAs(pair.Value), pair.Key.ToString());
            }
            Assert.That(remote.TryGetParameterValue(ERDM_Parameter.SELF_TEST_DESCRIPTION, out object missing), Is.EqualTo(all.ContainsKey(ERDM_Parameter.SELF_TEST_DESCRIPTION)));
            Assert.That(remote.TryGetParameterValue((ERDM_Parameter)0x7FEE, out missing), Is.False, "a parameter the device does not have");
            Assert.That(missing, Is.Null);
        }
    }
}
