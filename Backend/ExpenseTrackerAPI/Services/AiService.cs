using ExpenseTrackerAPI.DTOs;

namespace ExpenseTrackerAPI.Services;

public interface IAiService
{
    AiCategorizeResponse CategorizeExpense(string title, string? description, decimal amount);
    SpendingPrediction PredictNextMonth(IEnumerable<(string Month, decimal Amount, string Category)> history);
}

public class AiService : IAiService
{
    private static readonly Dictionary<string, (string[] Keywords, int CategoryId, string Color)> Rules = new()
    {
        ["Food & Dining"]    = (["restaurant","food","lunch","dinner","breakfast","cafe","coffee","pizza","burger","sushi","eat","meal","grocery","supermarket","zomato","swiggy","ubereats"], 1, "#FF6B6B"),
        ["Transportation"]   = (["uber","ola","taxi","bus","train","metro","fuel","petrol","diesel","parking","toll","flight","grab","lyft","auto"], 2, "#4ECDC4"),
        ["Shopping"]         = (["amazon","flipkart","mall","shop","store","clothes","shoes","fashion","myntra","ajio","purchase","buy"], 3, "#45B7D1"),
        ["Entertainment"]    = (["netflix","spotify","movie","cinema","concert","game","steam","youtube","prime","hotstar","disney","show"], 4, "#96CEB4"),
        ["Healthcare"]       = (["hospital","doctor","medicine","pharmacy","clinic","health","dental","gym","fitness","yoga","medical"], 5, "#FFEAA7"),
        ["Housing"]          = (["rent","mortgage","maintenance","repair","furniture","home","house","apartment","electricity","water"], 6, "#DDA0DD"),
        ["Travel"]           = (["hotel","airbnb","booking","trip","vacation","holiday","resort","tour","travel","visa"], 7, "#98D8C8"),
        ["Education"]        = (["course","book","tuition","school","college","university","udemy","coursera","class","study","exam"], 8, "#F7DC6F"),
        ["Utilities"]        = (["internet","wifi","phone","mobile","bill","electricity","gas","water","broadband","recharge"], 9, "#BB8FCE"),
        ["Personal Care"]    = (["salon","haircut","spa","beauty","cosmetics","skincare","grooming","barber"], 10, "#85C1E9"),
        ["Investments"]      = (["stock","mutual fund","sip","crypto","bitcoin","investment","trading","zerodha","groww"], 11, "#82E0AA"),
    };

    public AiCategorizeResponse CategorizeExpense(string title, string? description, decimal amount)
    {
        var text = $"{title} {description}".ToLowerInvariant();
        var scores = new Dictionary<string, int>();

        foreach (var (cat, (keywords, _, _)) in Rules)
            scores[cat] = keywords.Count(k => text.Contains(k));

        var best = scores.MaxBy(x => x.Value);
        if (best.Value == 0)
            return new AiCategorizeResponse("Others", 60, 12);

        var confidence = Math.Min(95, 65 + best.Value * 10);
        var (_, catId, _) = Rules[best.Key];
        return new AiCategorizeResponse(best.Key, confidence, catId);
    }

    public SpendingPrediction PredictNextMonth(IEnumerable<(string Month, decimal Amount, string Category)> history)
    {
        var list = history.ToList();
        if (list.Count == 0)
            return new SpendingPrediction(NextMonthLabel(), 0, 50, []);

        // Weighted moving average (recent months weighted more)
        var monthly = list.GroupBy(x => x.Month)
            .OrderBy(g => g.Key)
            .Select(g => g.Sum(x => x.Amount))
            .ToList();

        decimal predicted = monthly.Count switch
        {
            1 => monthly[0],
            2 => monthly[0] * 0.4m + monthly[1] * 0.6m,
            _ => monthly[^3] * 0.2m + monthly[^2] * 0.3m + monthly[^1] * 0.5m
        };

        var byCategory = list.GroupBy(x => x.Category)
            .Select(g => new CategorySpend(g.Key, null, null,
                g.Sum(x => x.Amount),
                predicted > 0 ? Math.Round(g.Sum(x => x.Amount) / list.Sum(x => x.Amount) * 100, 1) : 0))
            .OrderByDescending(x => x.Amount);

        return new SpendingPrediction(NextMonthLabel(), Math.Round(predicted, 2), 78, byCategory);
    }

    private static string NextMonthLabel()
    {
        var next = DateTime.UtcNow.AddMonths(1);
        return next.ToString("yyyy-MM");
    }
}
