using Ridgeline.Domain.Quotes;
using Ridgeline.Domain.Rules;

namespace Ridgeline.Application.Pipelines.Steps;

public static class ApprovalFacts
{
    public static Dictionary<Metric, decimal> For(Quote quote)
    {
        Dictionary<Metric, decimal> facts = [];
        if (quote.EffectiveDiscountPct is decimal discount)
        {
            facts[Metric.EffectiveDiscountPct] = discount;
        }

        if (quote.NetTotal is decimal netTotal)
        {
            facts[Metric.NetTotal] = netTotal;
        }

        return facts;
    }
}
