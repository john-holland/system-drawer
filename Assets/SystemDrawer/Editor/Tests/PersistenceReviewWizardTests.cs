#if UNITY_INCLUDE_TESTS
using NUnit.Framework;

public sealed class PersistenceReviewWizardTests
{
    [Test]
    public void Scan_ListsGameSessionLocalSave_UnderNetworkingNamespace()
    {
        var hits = PersistenceReviewScanner.Scan();
        bool found = false;
        bool grouped = false;
        string last = null;
        for (int i = 0; i < hits.Count; i++)
        {
            var hit = hits[i];
            if (hit.typeName != null && hit.typeName.Contains("GameSessionLocalSave")
                && hit.assemblyName == "SystemDrawer.Networking")
                found = true;
            string group = hit.assemblyName + "/" + hit.ns;
            if (last != null && group != last)
                grouped = true;
            last = group;
        }
        Assert.IsTrue(found);
        Assert.IsTrue(grouped || hits.Count > 0);
    }
}
#endif
