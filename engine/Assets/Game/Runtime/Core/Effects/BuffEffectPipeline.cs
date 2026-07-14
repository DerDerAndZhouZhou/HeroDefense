using System;

namespace GuardBridge.Core.Effects
{
    public sealed class BuffEffectPipeline
    {
        private readonly RunContext context;
        private readonly BuffEffectCatalog catalog;

        public BuffEffectPipeline(
            RunContext context,
            BuffEffectCatalog catalog)
        {
            this.context = context ??
                throw new ArgumentNullException(nameof(context));
            this.catalog = catalog ??
                throw new ArgumentNullException(nameof(catalog));
        }

        public static BuffEffectPipeline CreateDefault(RunContext context)
        {
            return new BuffEffectPipeline(
                context,
                BuffEffectCatalog.CreateDefault());
        }

        public void Apply(string id, int magnitude)
        {
            var definition = catalog.Get(id);
            var value = definition.UsesMagnitude
                ? magnitude
                : definition.Value;

            switch (definition.Kind)
            {
                case BuffEffectKind.MultiplyAttack:
                    context.MultiplyAttack(value);
                    break;
                case BuffEffectKind.AddAttack:
                    context.AddAttack(value);
                    break;
                case BuffEffectKind.AddPerson:
                    context.AddPerson();
                    break;
                case BuffEffectKind.AddFireRatePercent:
                    context.AddFireRatePercent(value);
                    break;
                case BuffEffectKind.AddPenetration:
                    context.AddPenetration(value);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(
                        nameof(definition.Kind),
                        definition.Kind,
                        "Unsupported buff effect kind.");
            }
        }
    }
}
