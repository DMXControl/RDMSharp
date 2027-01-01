using System.Reflection;

namespace RDMSharpTests;

public class TestEManufacturer
{
    [Test]
    public void TheManufacturersAreSortedByIdAndEachHasAName()
    {
        var fields = typeof(EManufacturer).GetFields(BindingFlags.Public | BindingFlags.Static).OrderBy(f => f.MetadataToken).ToList();
        var ids = fields.Select(f => (ushort)(EManufacturer)f.GetValue(null)!).ToList();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(ids, Is.Ordered.And.Unique);
            Assert.That(fields.Where(f => string.IsNullOrWhiteSpace(f.GetCustomAttribute<System.ComponentModel.DescriptionAttribute>()?.Description)), Is.Empty);
            Assert.That(ids, Has.None.InRange((ushort)0x7FF0, ushort.MaxValue), "reserved for prototypes and dynamic UIDs: nobody's");
        }
    }

    [TestCase(0x0000, "ESTA")]
    [TestCase(0x02B0, "DMXControlProjects_eV")]
    [TestCase(0x4D50, "Martin_Professional_AS")]
    [TestCase(0x5253, "Robe_Show_Lighting_sro")]
    [TestCase(0x7EED, "Look_Solutions_GmbH_and_Co_KG")]
    public void TheNamesStayAsTheyWere(int id, string name)
        => Assert.That(((EManufacturer)id).ToString(), Is.EqualTo(name));
}
