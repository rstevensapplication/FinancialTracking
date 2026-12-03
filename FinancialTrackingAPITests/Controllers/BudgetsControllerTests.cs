using FinancialTrackingAPI.Controllers;
using FinancialTrackingAPI.Interfaces;
using FinancialTrackingAPI.Models;
using FinancialTrackingAPI.Models.DTOs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using FinancialTrackingAPI.Options;
using Microsoft.Extensions.Options;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using System;
using System.Collections.Generic;
using System.Text;

namespace FinancialTrackingAPITests.Controllers
{
    public class BudgetsControllerTests
    {
        private readonly IBudgetHandler _budgetHandler = Substitute.For<IBudgetHandler>();
        private readonly FinancialTrackingOptions _options = Helper.GetDefaultTestOptions();
        private readonly BudgetsController _controller;

        public BudgetsControllerTests()
        {
            _controller = new BudgetsController(_budgetHandler, Options.Create(_options));
        }

        private static DateOnly ThisMonth => new(DateTime.Today.Year, DateTime.Today.Month, 1);

        private static ProjectedExpenseDto CreateExpense(BudgetCategory category, int? automaticApplicationDay) => new()
        {
            Id = Guid.NewGuid(),
            Name = Guid.NewGuid().ToString(),
            Amount = 10M,
            Category = category,
            AutomaticApplicationDay = automaticApplicationDay
        };


        [Fact]
        public async Task GetExpensesAsync_ReturnsHandlerResult()
        {
            var expectedItems = new List<ProjectedExpenseDto>()
            {
                new()
                {
                    Name = Guid.NewGuid().ToString(),
                    Amount = 10M,
                    Category = BudgetCategory.Bill
                },
                new()
                {
                    Name = Guid.NewGuid().ToString(),
                    Amount = 10M,
                    Category = BudgetCategory.Bill
                }
            };
            _budgetHandler.GetAsync(Arg.Any<CancellationToken>()).Returns(expectedItems);

            var result = await _controller.GetExpensesAsync(CancellationToken.None);
            var returnedItems = Assert.IsType<List<ProjectedExpenseDto>>(Assert.IsType<OkObjectResult>(result).Value);

            Assert.Equivalent(expectedItems, returnedItems, strict: true);
        }

        [Theory]
        [InlineData(BudgetCategory.Emergency)]
        [InlineData(BudgetCategory.Resource)]
        [InlineData(BudgetCategory.Bill)]
        public async Task AddExpenseAsync_WithInvalidCategoryAndAutomaticApplication_ReturnsBadRequest(BudgetCategory category)
        {
            var expense = CreateExpense(category, 15);

            var result = await _controller.AddExpenseAsync(expense, CancellationToken.None);
            var error = Assert.IsType<ModelValidationResult>(Assert.IsType<BadRequestObjectResult>(result).Value);

            Assert.Multiple(
                () => Assert.Equal(nameof(ProjectedExpenseDto.AutomaticApplicationDay), error.MemberName),
                () => _budgetHandler.DidNotReceiveWithAnyArgs().AddAsync(default!, default));
        }

        [Theory]
        [InlineData(BudgetCategory.Emergency)]
        [InlineData(BudgetCategory.Bill)]
        [InlineData(BudgetCategory.Subscription)]
        public async Task AddExpenseAsync_WithoutAutomaticApplication_PassesToHandler(BudgetCategory category)
        {
            var expense = CreateExpense(category, null);
            var expectedId = Guid.NewGuid();
            _budgetHandler.AddAsync(expense, Arg.Any<CancellationToken>()).Returns(expectedId);

            var result = await _controller.AddExpenseAsync(expense, CancellationToken.None);
            var returnedId = Assert.IsType<Guid>(Assert.IsType<OkObjectResult>(result).Value);

            Assert.Multiple(
                () => Assert.Equal(expectedId, returnedId),
                () => _budgetHandler.Received(1).AddAsync(expense, Arg.Any<CancellationToken>()));
        }

        [Fact]
        public async Task AddExpenseAsync_WhenPayloadValid_PassesToHandler()
        {
            var expense = CreateExpense(BudgetCategory.Subscription, 15);
            var expectedId = Guid.NewGuid();
            _budgetHandler.AddAsync(expense, Arg.Any<CancellationToken>()).Returns(expectedId);

            var result = await _controller.AddExpenseAsync(expense, CancellationToken.None);
            var returnedId = Assert.IsType<Guid>(Assert.IsType<OkObjectResult>(result).Value);

            Assert.Multiple(
                () => Assert.Equal(expectedId, returnedId),
                () => _budgetHandler.Received(1).AddAsync(expense, Arg.Any<CancellationToken>()));
        }


        [Theory]
        [InlineData(BudgetCategory.Emergency)]
        [InlineData(BudgetCategory.Resource)]
        [InlineData(BudgetCategory.Bill)]
        public async Task EditExpenseAsync_WithInvalidCategoryAndAutomaticApplication_ReturnsBadRequest(BudgetCategory category)
        {
            var expense = CreateExpense(category, 15);

            var result = await _controller.EditExpenseAsync(expense, CancellationToken.None);
            var error = Assert.IsType<ModelValidationResult>(Assert.IsType<BadRequestObjectResult>(result).Value);

            Assert.Multiple(
                () => Assert.Equal(nameof(ProjectedExpenseDto.AutomaticApplicationDay), error.MemberName),
                () => _budgetHandler.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default));
        }

        [Fact]
        public async Task EditExpenseAsync_WhenHandlerThrowsKeyNotFound_ReturnsNotFound()
        {
            var expense = CreateExpense(BudgetCategory.Subscription, 15);
            _budgetHandler.UpdateAsync(expense, Arg.Any<CancellationToken>()).ThrowsAsync(new KeyNotFoundException());

            var result = await _controller.EditExpenseAsync(expense, CancellationToken.None);

            Assert.IsType<NotFoundResult>(result);
        }

        [Theory]
        [InlineData(BudgetCategory.Emergency)]
        [InlineData(BudgetCategory.Bill)]
        [InlineData(BudgetCategory.Subscription)]
        public async Task EditExpenseAsync_WithoutAutomaticApplication_PassesToHandler(BudgetCategory category)
        {
            var expense = CreateExpense(category, null);

            var result = await _controller.EditExpenseAsync(expense, CancellationToken.None);

            Assert.Multiple(
                () => Assert.IsType<OkResult>(result),
                () => _budgetHandler.Received(1).UpdateAsync(expense, Arg.Any<CancellationToken>()));
        }

        [Fact]
        public async Task EditExpenseAsync_WhenPayloadValid_PassesToHandler()
        {
            var expense = CreateExpense(BudgetCategory.Subscription, 15);

            var result = await _controller.EditExpenseAsync(expense, CancellationToken.None);

            Assert.Multiple(
                () => Assert.IsType<OkResult>(result),
                () => _budgetHandler.Received(1).UpdateAsync(expense, Arg.Any<CancellationToken>()));
        }


        [Fact]
        public async Task DeleteExpenseAsync_WhenHandlerThrowsKeyNotFound_ReturnsNotFound()
        {
            var id = Guid.NewGuid();
            _budgetHandler.DeleteAsync(id, Arg.Any<CancellationToken>()).ThrowsAsync(new KeyNotFoundException());

            var result = await _controller.DeleteExpenseAsync(id, CancellationToken.None);

            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task DeleteExpenseAsync_WhenPayloadValid_PassesToHandler()
        {
            var id = Guid.NewGuid();

            var result = await _controller.DeleteExpenseAsync(id, CancellationToken.None);

            Assert.Multiple(
                () => Assert.IsType<OkResult>(result),
                () => _budgetHandler.Received(1).DeleteAsync(id, Arg.Any<CancellationToken>()));
        }


        [Fact]
        public async Task GetSuggestedExpensesAsync_WithNoDates_UsesWindowEndingLastMonth()
        {
            var result = await _controller.GetSuggestedExpensesAsync(null, null, CancellationToken.None);

            Assert.Multiple(
                () => Assert.IsType<OkObjectResult>(result),
                () => _budgetHandler.Received(1).GetSuggestedAsync(
                    ThisMonth.AddMonths(0 - _options.SuggestedExpenseWindowMonths),
                    ThisMonth.AddDays(-1),
                    Arg.Any<CancellationToken>()));
        }

        [Fact]
        public async Task GetSuggestedExpensesAsync_WithEndInCurrentMonth_IncludesCurrentMonth()
        {
            var endOfThisMonth = ThisMonth.AddMonths(1).AddDays(-1);

            var result = await _controller.GetSuggestedExpensesAsync(null, ThisMonth, CancellationToken.None);

            Assert.Multiple(
                () => Assert.IsType<OkObjectResult>(result),
                () => _budgetHandler.Received(1).GetSuggestedAsync(
                    ThisMonth.AddMonths(1 - _options.SuggestedExpenseWindowMonths),
                    endOfThisMonth,
                    Arg.Any<CancellationToken>()));
        }

        [Fact]
        public async Task GetSuggestedExpensesAsync_RoundsToWholeMonths()
        {
            var result = await _controller.GetSuggestedExpensesAsync(new DateOnly(2025, 3, 15), new DateOnly(2025, 8, 10), CancellationToken.None);

            Assert.Multiple(
                () => Assert.IsType<OkObjectResult>(result),
                () => _budgetHandler.Received(1).GetSuggestedAsync(new DateOnly(2025, 3, 1), new DateOnly(2025, 8, 31), Arg.Any<CancellationToken>()));
        }

        [Fact]
        public async Task GetSuggestedExpensesAsync_WithStartLaterInEndsMonth_IsAllowed()
        {
            var result = await _controller.GetSuggestedExpensesAsync(new DateOnly(2025, 8, 20), new DateOnly(2025, 8, 10), CancellationToken.None);

            Assert.Multiple(
                () => Assert.IsType<OkObjectResult>(result),
                () => _budgetHandler.Received(1).GetSuggestedAsync(new DateOnly(2025, 8, 1), new DateOnly(2025, 8, 31), Arg.Any<CancellationToken>()));
        }

        [Fact]
        public async Task GetSuggestedExpensesAsync_WithEndInFutureMonth_ReturnsBadRequest()
        {
            var result = await _controller.GetSuggestedExpensesAsync(null, ThisMonth.AddMonths(1), CancellationToken.None);
            var error = Assert.IsType<ModelValidationResult>(Assert.IsType<BadRequestObjectResult>(result).Value);

            Assert.Multiple(
                () => Assert.Equal("end", error.MemberName),
                () => _budgetHandler.DidNotReceiveWithAnyArgs().GetSuggestedAsync(default, default, default));
        }

        [Fact]
        public async Task GetSuggestedExpensesAsync_WithStartAfterEnd_ReturnsBadRequest()
        {
            var result = await _controller.GetSuggestedExpensesAsync(new DateOnly(2025, 3, 1), new DateOnly(2025, 2, 10), CancellationToken.None);
            var error = Assert.IsType<ModelValidationResult>(Assert.IsType<BadRequestObjectResult>(result).Value);

            Assert.Multiple(
                () => Assert.Equal("start", error.MemberName),
                () => _budgetHandler.DidNotReceiveWithAnyArgs().GetSuggestedAsync(default, default, default));
        }

        [Fact]
        public async Task GetSuggestedExpensesAsync_ReturnsHandlerResult()
        {
            var expectedItems = new List<ProjectedExpenseDto>() { new() { Name = Guid.NewGuid().ToString(), Amount = 10M, Category = BudgetCategory.Bill } };
            _budgetHandler.GetSuggestedAsync(default, default, default).ReturnsForAnyArgs(expectedItems);

            var result = await _controller.GetSuggestedExpensesAsync(null, null, CancellationToken.None);

            Assert.Equivalent(expectedItems, Assert.IsType<List<ProjectedExpenseDto>>(Assert.IsType<OkObjectResult>(result).Value), strict: true);
        }
    }
}
