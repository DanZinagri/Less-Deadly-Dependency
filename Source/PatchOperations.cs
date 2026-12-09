using System.Xml;
using Verse;

namespace LessDeadlyDependency
{
    // Runs its one child operation only when the final-stage setting matches <coma> (true = coma, false = chronic
    // deficiency; left out = either). Mod classes are created before patches are applied, so the settings are
    // already loaded here. A skipped patch reports success, or the game logs it as failed.
    public class PatchOperationMode : PatchOperation
    {
        protected PatchOperation operation = null; // filled in from XML
        protected bool? coma = null; // filled in from XML

        protected virtual bool Wanted => LessDeadlyDependencyMod.settings == null || coma == null || coma == LessDeadlyDependencyMod.settings.comaMode;

        protected override bool ApplyWorker(XmlDocument xml)
        {
            if (!Wanted)
            {
                return true;
            }
            return operation != null && operation.Apply(xml);
        }
    }

    // The same, and also skipped while the Ogrok setting is off.
    public class PatchOperationOgrok : PatchOperationMode
    {
        protected override bool Wanted => base.Wanted && (LessDeadlyDependencyMod.settings == null || LessDeadlyDependencyMod.settings.includeOgrokMeat);
    }

    // Sets the text of every node matching <xpath> to the text of the single node at <from>. Used so a patched-in
    // stage follows the target mod's own severity values instead of repeating them here, where they would go stale.
    public class PatchOperationCopyValue : PatchOperationPathed
    {
        protected string from = null; // filled in from XML

        protected override bool ApplyWorker(XmlDocument xml)
        {
            XmlNode source = xml.SelectSingleNode(from);
            if (source == null)
            {
                return false;
            }
            bool found = false;
            foreach (XmlNode node in xml.SelectNodes(xpath))
            {
                node.InnerText = source.InnerText;
                found = true;
            }
            return found;
        }
    }
}
