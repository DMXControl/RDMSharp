using RDMSharp.RDM.Device;

namespace RDMSharpTests.Devices;

/// <summary>
/// What a device does that is not as the standard says is documented per parameter (<see cref="ParameterMetadata"/>): per kind, how often,
/// which devices, the last example.
/// </summary>
public class TestParameterAnomaly
{
    private static readonly UID DEVICE_A = new UID(0x676C, 0x000FFFFF);
    private static readonly UID DEVICE_B = new UID(0x676C, 0x000FFFFD);

    [Test]
    public void TestAnomaliesAreCollectedPerKind()
    {
        var metadata = new ParameterMetadata(ERDM_Parameter.CURVE_DESCRIPTION);
        var reported = new List<ParameterAnomaly>();
        metadata.AnomalyReported += (_, a) => reported.Add(a);

        metadata.ReportAnomaly(EParameterAnomaly.WrongNackForMissingIndex, DEVICE_A, "index 4: UNSUPPORTED_COMMAND_CLASS instead of DATA_OUT_OF_RANGE");
        metadata.ReportAnomaly(EParameterAnomaly.WrongNackForMissingIndex, DEVICE_B, "index 5: UNSUPPORTED_COMMAND_CLASS instead of DATA_OUT_OF_RANGE");
        metadata.ReportAnomaly(EParameterAnomaly.WrongNackForMissingIndex, DEVICE_A, null);
        metadata.ReportAnomaly(EParameterAnomaly.FaultyPayloadIgnored, DEVICE_A, "PDL 1, the define needs 2");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(metadata.Anomalies, Has.Count.EqualTo(2), "one entry per kind");
            var wrongNack = metadata.Anomalies.Single(a => a.Kind == EParameterAnomaly.WrongNackForMissingIndex);
            Assert.That(wrongNack.Parameter, Is.EqualTo(ERDM_Parameter.CURVE_DESCRIPTION));
            Assert.That(wrongNack.Count, Is.EqualTo(3));
            Assert.That(wrongNack.Devices, Is.EquivalentTo(new[] { DEVICE_A, DEVICE_B }));
            Assert.That(wrongNack.Detail, Does.StartWith("index 5"), "the last example is kept, an empty one does not replace it");
            Assert.That(wrongNack.Description, Does.Contain("DATA_OUT_OF_RANGE"), "the general text of the kind");
            Assert.That(reported, Has.Count.EqualTo(4), "every report is announced");
        }
    }

    [Test]
    public void TestEveryKindHasADescription()
    {
        foreach (EParameterAnomaly kind in Enum.GetValues<EParameterAnomaly>())
        {
            var metadata = new ParameterMetadata(ERDM_Parameter.DEVICE_INFO);
            var anomaly = metadata.ReportAnomaly(kind, DEVICE_A, null);
            Assert.That(anomaly.Description, Is.Not.EqualTo(kind.ToString()), $"{kind} has no description");
        }
    }
}
