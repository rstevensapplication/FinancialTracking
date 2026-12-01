using FinancialTrackingAPI.Interfaces;
using FinancialTrackingAPI.Models;
using FinancialTrackingAPI.Options;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace FinancialTrackingAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UtilitiesController : ControllerBase
    {
        private readonly IBudgetHandler _budgetHandler;
        private readonly IExpenseHandler _expenseHandler;
        private readonly FinancialTrackingOptions _options;
        public UtilitiesController(IOptions<FinancialTrackingOptions> options, IBudgetHandler budgetHandler, IExpenseHandler expenseHandler)
        {
            _options = options.Value;
            _budgetHandler = budgetHandler;
            _expenseHandler = expenseHandler;
        }

        [HttpGet("CheckApiOnline")]
        [AllowAnonymous]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public IActionResult CheckApiOnline() => Ok();

        [HttpGet("ExpectedNames")]
        [ProducesResponseType<Dictionary<BudgetCategory, List<string>>>(StatusCodes.Status200OK)]
        public async Task<IActionResult> GetExpectedNamesAsync(CancellationToken cancellationToken)
            => Ok(
                MergeDictionaryLists(_options.DefaultCategoryNames, 
                MergeDictionaryLists(
                    await _budgetHandler.GetCategoryNamesAsync(cancellationToken), 
                    await _expenseHandler.GetRecentCategoryNamesAsync(DateOnly.FromDateTime(DateTime.Now - _options.ExpectedNamesHistorySpan), cancellationToken))));


        private Dictionary<TKey, List<TValue>> MergeDictionaryLists<TKey, TValue>(Dictionary<TKey, List<TValue>> first, Dictionary<TKey, List<TValue>> second) where TKey : notnull
            => MergeDictionaries(first, second, (firstList, secondList) => (firstList ?? []).Union(secondList ?? []).ToList());
        private Dictionary<TKey, TValue> MergeDictionaries<TKey, TValue>(Dictionary<TKey, TValue> first, Dictionary<TKey, TValue> second, Func<TValue?, TValue?, TValue> mergeValues) where TKey : notnull
            => first.Keys.Union(second.Keys).ToDictionary(key => key, key => mergeValues(first.ContainsKey(key) ? first[key] : default, second.ContainsKey(key) ? second[key] : default));
    }
}
