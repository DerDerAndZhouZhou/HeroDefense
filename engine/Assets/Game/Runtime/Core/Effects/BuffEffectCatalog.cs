using System;
using System.Collections.Generic;

namespace GuardBridge.Core.Effects
{
    public enum BuffEffectKind
    {
        MultiplyAttack,
        AddAttack,
        AddPerson,
        AddFireRatePercent,
        AddPenetration
    }

    public sealed class BuffEffectDefinition
    {
        public BuffEffectDefinition(
            BuffEffectKind kind,
            int value,
            bool usesMagnitude)
        {
            Kind = kind;
            Value = value;
            UsesMagnitude = usesMagnitude;
        }

        public BuffEffectKind Kind { get; }

        public int Value { get; }

        public bool UsesMagnitude { get; }
    }

    public sealed class BuffEffectCatalog
    {
        private readonly IReadOnlyDictionary<string, BuffEffectDefinition>
            definitions;

        private BuffEffectCatalog(
            IReadOnlyDictionary<string, BuffEffectDefinition> definitions)
        {
            this.definitions = definitions ??
                throw new ArgumentNullException(nameof(definitions));
        }

        public static BuffEffectCatalog CreateDefault()
        {
            return new BuffEffectCatalog(
                new Dictionary<string, BuffEffectDefinition>(
                    StringComparer.Ordinal)
                {
                    ["attack_x2"] = new BuffEffectDefinition(
                        BuffEffectKind.MultiplyAttack,
                        2,
                        false),
                    ["attack_plus_2"] = new BuffEffectDefinition(
                        BuffEffectKind.AddAttack,
                        2,
                        false),
                    ["people_plus_1"] = new BuffEffectDefinition(
                        BuffEffectKind.AddPerson,
                        1,
                        false),
                    ["reward_fire_rate"] = new BuffEffectDefinition(
                        BuffEffectKind.AddFireRatePercent,
                        0,
                        true),
                    ["gate_attack"] = new BuffEffectDefinition(
                        BuffEffectKind.AddAttack,
                        0,
                        true),
                    ["penetration_plus"] = new BuffEffectDefinition(
                        BuffEffectKind.AddPenetration,
                        0,
                        true)
                });
        }

        public BuffEffectDefinition Get(string id)
        {
            if (id == null || !definitions.TryGetValue(id, out var definition))
            {
                throw new ArgumentException(
                    "Unknown buff effect id: " + (id ?? "<null>"),
                    nameof(id));
            }

            return definition;
        }
    }
}
