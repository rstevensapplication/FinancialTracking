using FinancialTrackingAPI.Controllers;
using FinancialTrackingAPI.Interfaces;
using FinancialTrackingAPI.Models;
using FinancialTrackingAPI.Options;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace FinancialTrackingAPITests.Controllers
{
    public class UtilitiesControllerTests
    {
        private readonly IBudgetHandler _budgetHandler = Substitute.For<IBudgetHandler>();
        private readonly IExpenseHandler _expenseHandler = Substitute.For<IExpenseHandler>();
        private readonly FinancialTrackingOptions _options = Helper.GetDefaultTestOptions();
        private readonly UtilitiesController _controller;

        public UtilitiesControllerTests()
        {
            _controller = new UtilitiesController(Options.Create(_options), _budgetHandler, _expenseHandler);
        }

        [Fact]
        public async Task GetExpectedNamesAsync_RequestsNamesWithinHistorySpanOnly()
        {
            var expectedDate = DateOnly.FromDateTime(DateTime.Now - _options.ExpectedNamesHistorySpan); 
            _budgetHandler.GetCategoryNamesAsync(Arg.Any<CancellationToken>()).Returns([]);
            _expenseHandler.GetRecentCategoryNamesAsync(Arg.Any<DateOnly>(), Arg.Any<CancellationToken>()).Returns([]);
            await _controller.GetExpectedNamesAsync(CancellationToken.None);
            await _expenseHandler.Received(1).GetRecentCategoryNamesAsync(expectedDate, Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task GetExpectedNamesAsync_AvoidsDuplicates()
        {
            var budgetCategories = Enum.GetValues<BudgetCategory>().ToDictionary(key => key, key => new List<string>() { Guid.NewGuid().ToString(), Guid.NewGuid().ToString()});
            var expenseCategories = Enum.GetValues<BudgetCategory>().ToDictionary(key => key, key => new List<string>() { Guid.NewGuid().ToString(), Guid.NewGuid().ToString()});

            foreach (var kvp in budgetCategories)
                if (_options.DefaultCategoryNames.ContainsKey(kvp.Key))
                    budgetCategories[kvp.Key].Add(_options.DefaultCategoryNames[kvp.Key].Last());
            foreach (var kvp in expenseCategories)
                if (_options.DefaultCategoryNames.ContainsKey(kvp.Key))
                    expenseCategories[kvp.Key].Add(_options.DefaultCategoryNames[kvp.Key].Last());

            _budgetHandler.GetCategoryNamesAsync(Arg.Any<CancellationToken>()).Returns(budgetCategories);
            _expenseHandler.GetRecentCategoryNamesAsync(Arg.Any<DateOnly>(), Arg.Any<CancellationToken>()).Returns(expenseCategories);

            var result = await _controller.GetExpectedNamesAsync(CancellationToken.None);
            var names = Assert.IsType<Dictionary<BudgetCategory, List<string>>>(Assert.IsType<OkObjectResult>(result).Value);

            //fails if setup doesn't include all enum values in each item; acceptable limitation
            Assert.Multiple(
                () => Assert.Equivalent(Enum.GetValues<BudgetCategory>(), names.Keys, strict: true),
                () => Assert.All(names, kvp => Assert.Equivalent(_options.DefaultCategoryNames[kvp.Key].Union(budgetCategories[kvp.Key]).Union(expenseCategories[kvp.Key]), names[kvp.Key], strict: true))
            );

        }
    }
}
