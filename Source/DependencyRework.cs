using System.Collections.Generic;
using System.Reflection;
using RimWorld;
using Verse;

namespace LessDeadlyDependency
{
    // Turns each dependency hediff's coma stage into a non-lethal "chronic deficiency" plateau, once at startup.
    // Severity keeps climbing until that stage and then stops (maxSeverity), so the pawn stays there until a dose
    // resets it. With the coma setting on, the coma stage is kept as it is and only what follows it (death) goes.
    [StaticConstructorOnStartup]
    public static class DependencyRework
    {
        private const string HussarHediff = "VREH_GeneticDrugNeed_Luci";
        private const string HussarGene = "VREH_ChemicalDependency_Luciferium";
        private const string OgrokHediff = "VX_MeatCraving";

        static DependencyRework()
        {
            if (!ModsConfig.BiotechActive)
            {
                return;
            }
            Rework(HediffDefOf.GeneticDrugNeed);

            if (LessDeadlyDependencyMod.HussarIncluded)
            {
                HediffDef hussarHediff = DefDatabase<HediffDef>.GetNamedSilentFail(HussarHediff);
                if (hussarHediff != null && Rework(hussarHediff))
                {
                    // Its description is a copy of the vanilla one, which the Patches folder already rewrote.
                    hussarHediff.description = HediffDefOf.GeneticDrugNeed.description;
                    GeneDef gene = DefDatabase<GeneDef>.GetNamedSilentFail(HussarGene);
                    if (gene != null)
                    {
                        gene.description = (LessDeadlyDependencyMod.settings.comaMode ? "LDD_HussarLuciferiumGeneDescComa" : "LDD_HussarLuciferiumGeneDesc").Translate();
                        typeof(GeneDef).GetField("cachedDescription", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(gene, null);
                    }
                }
            }

            if (LessDeadlyDependencyMod.OgrokIncluded && !LessDeadlyDependencyMod.settings.comaMode)
            {
                // The XML patch (Mods/Ogrok) added the chronic stage as the last one, with the default caps.
                HediffDef ogrokHediff = DefDatabase<HediffDef>.GetNamedSilentFail(OgrokHediff);
                if (ogrokHediff != null && ogrokHediff.lethalSeverity < 0f && !ogrokHediff.stages.NullOrEmpty())
                {
                    ogrokHediff.stages[ogrokHediff.stages.Count - 1].capMods = ChronicCaps();
                }
            }
        }

        private static List<PawnCapacityModifier> ChronicCaps()
        {
            LessDeadlyDependencySettings settings = LessDeadlyDependencyMod.settings;
            return new List<PawnCapacityModifier>
            {
                new PawnCapacityModifier { capacity = PawnCapacityDefOf.Consciousness, setMax = settings.consciousnessCap },
                new PawnCapacityModifier { capacity = PawnCapacityDefOf.Moving, setMax = settings.movingCap },
                new PawnCapacityModifier { capacity = PawnCapacityDefOf.Manipulation, setMax = settings.manipulationCap },
                new PawnCapacityModifier { capacity = PawnCapacityDefOf.Sight, setMax = settings.sightCap },
                new PawnCapacityModifier { capacity = PawnCapacityDefOf.Hearing, setMax = settings.hearingCap }
            };
        }

        private static bool Rework(HediffDef def)
        {
            // The coma stage is the first one that caps consciousness below the waking threshold. It has to be at
            // index 2 or later: Hediff_ChemicalDependency.ShouldSatify (the "go take the drug" job and caravan
            // auto-dosing) reads stages[2], which must survive.
            int index = def.stages?.FindIndex(IsComaStage) ?? -1;
            if (index < 2)
            {
                Log.Warning("[Less Deadly Dependency] " + def.defName + " has no coma stage at index 2 or later; left unchanged.");
                return false;
            }

            HediffStage stage = def.stages[index];
            stage.lifeThreatening = false;
            if (!LessDeadlyDependencyMod.settings.comaMode)
            {
                stage.label = "LDD_ChronicDeficiency".Translate();
                stage.untranslatedLabel = stage.label;
                stage.overrideLabel = null;
                stage.capMods = ChronicCaps();
            }
            // Hussar's version has a further stage that sets consciousness to 0, which kills on its own.
            def.stages.RemoveRange(index + 1, def.stages.Count - index - 1);

            def.maxSeverity = stage.minSeverity;
            def.lethalSeverity = -1f;
            return true;
        }

        private static bool IsComaStage(HediffStage stage)
        {
            return stage.capMods != null && stage.capMods.Any(m => m.capacity == PawnCapacityDefOf.Consciousness && m.setMax < LessDeadlyDependencySettings.MinConsciousnessCap);
        }
    }
}
