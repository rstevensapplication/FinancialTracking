using FinancialTrackingAPI.Controllers;
using FinancialTrackingAPI.Interfaces;
using FinancialTrackingAPI.Models;
using FinancialTrackingAPI.Models.DTOs;
using FinancialTrackingAPI.Options;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.Extensions.Options;
using NSubstitute;
using System;
using System.Collections.Generic;
using System.Text;

namespace FinancialTrackingAPITests.Controllers
{
    public class HistoryControllerTests
    {
        private readonly IHistoryHandler _historyHandler = Substitute.For<IHistoryHandler>();
        private readonly IExpenseHandler _expenseHandler = Substitute.For<IExpenseHandler>();
        private readonly FinancialTrackingOptions _options = Helper.GetDefaultTestOptions();
        private readonly HistoryController _controller;

        public HistoryControllerTests()
        {
            _controller = new HistoryController(Options.Create(_options), _historyHandler, _expenseHandler);
        }

        private static DateOnly Today => DateOnly.FromDateTime(DateTime.Now);


        [Fact]
        public async Task GetGraphAsync_WithStartAfterEnd_ReturnsBadRequest()
        {
            var result = await _controller.GetGraphAsync(null, new DateOnly(2026, 2, 1), new DateOnly(2026, 1, 1), CancellationToken.None);
            var error = Assert.IsType<ModelValidationResult>(Assert.IsType<BadRequestObjectResult>(result).Value);

            Assert.Multiple(
                () => Assert.Equal("start", error.MemberName),
                () => _expenseHandler.DidNotReceiveWithAnyArgs().ApplyAutomaticExpensesAsync(default),
                () => _historyHandler.DidNotReceiveWithAnyArgs().GetAsync(default, default, default, default));
        }

        [Fact]
        public async Task GetGraphAsync_WithProjectionBeforeStart_ReturnsBadRequest()
        {
            var result = await _controller.GetGraphAsync(new DateOnly(2025, 12, 1), new DateOnly(2026, 1, 1), null, CancellationToken.None);
            var error = Assert.IsType<ModelValidationResult>(Assert.IsType<BadRequestObjectResult>(result).Value);

            Assert.Multiple(
                () => Assert.Equal("projectionDate", error.MemberName),
                () => _expenseHandler.DidNotReceiveWithAnyArgs().ApplyAutomaticExpensesAsync(default),
                () => _historyHandler.DidNotReceiveWithAnyArgs().GetAsync(default, default, default, default));
        }

        [Fact]
        public async Task GetGraphAsync_WithProjectionAfterEnd_ReturnsBadRequest()
        {
            var result = await _controller.GetGraphAsync(new DateOnly(2026, 3, 1), null, new DateOnly(2026, 2, 1), CancellationToken.None);
            var error = Assert.IsType<ModelValidationResult>(Assert.IsType<BadRequestObjectResult>(result).Value);

            Assert.Multiple(
                () => Assert.Equal("projectionDate", error.MemberName),
                () => _expenseHandler.DidNotReceiveWithAnyArgs().ApplyAutomaticExpensesAsync(default),
                () => _historyHandler.DidNotReceiveWithAnyArgs().GetAsync(default, default, default, default));
        }


        [Fact]
        public async Task GetGraphAsync_WithNoDates_UsesDefaultRange()
        {
            var expectedStart = Today.AddMonths(0 - _options.DefaultHistoryMonths);

            var result = await _controller.GetGraphAsync(null, null, null, CancellationToken.None);

            Assert.Multiple(
                () => Assert.IsType<OkObjectResult>(result),
                () => _historyHandler.Received(1).GetAsync(expectedStart, expectedStart, Today, Arg.Any<CancellationToken>()));
        }

        [Fact]
        public async Task GetGraphAsync_WithAllDates_PassesToHandler()
        {
            var projectionDate = new DateOnly(2026, 2, 1);
            var start = new DateOnly(2026, 1, 1);
            var end = new DateOnly(2026, 3, 1);

            var result = await _controller.GetGraphAsync(projectionDate, start, end, CancellationToken.None);

            Assert.Multiple(
                () => Assert.IsType<OkObjectResult>(result),
                () => _historyHandler.Received(1).GetAsync(projectionDate, start, end, Arg.Any<CancellationToken>()));
        }

        [Fact]
        public async Task GetGraphAsync_WithProjectionBeforeDefaultStart_ExtendsStart()
        {
            var end = new DateOnly(2026, 6, 1);
            var projectionDate = end.AddMonths(0 - _options.DefaultHistoryMonths - 1);

            var result = await _controller.GetGraphAsync(projectionDate, null, end, CancellationToken.None);

            Assert.Multiple(
                () => Assert.IsType<OkObjectResult>(result),
                () => _historyHandler.Received(1).GetAsync(projectionDate, projectionDate, end, Arg.Any<CancellationToken>()));
        }

        [Fact]
        public async Task GetGraphAsync_WithProjectionInFutureMonth_ReturnsBadRequest()
        {
            var nextMonth = new DateOnly(Today.Year, Today.Month, 1).AddMonths(1);

            var result = await _controller.GetGraphAsync(nextMonth, null, null, CancellationToken.None);
            var error = Assert.IsType<ModelValidationResult>(Assert.IsType<BadRequestObjectResult>(result).Value);

            Assert.Multiple(
                () => Assert.Equal("projectionDate", error.MemberName),
                () => _expenseHandler.DidNotReceiveWithAnyArgs().ApplyAutomaticExpensesAsync(default),
                () => _historyHandler.DidNotReceiveWithAnyArgs().GetAsync(default, default, default, default));
        }

        [Fact]
        public async Task GetGraphAsync_WithProjectionAfterDefaultEnd_ExtendsEnd()
        {
            // later than today but still in the current month, so it's allowed (on the last day of a month it equals today)
            var projectionDate = new DateOnly(Today.Year, Today.Month, DateTime.DaysInMonth(Today.Year, Today.Month));
            var expectedStart = Today.AddMonths(0 - _options.DefaultHistoryMonths);

            var result = await _controller.GetGraphAsync(projectionDate, null, null, CancellationToken.None);

            Assert.Multiple(
                () => Assert.IsType<OkObjectResult>(result),
                () => _historyHandler.Received(1).GetAsync(projectionDate, expectedStart, projectionDate, Arg.Any<CancellationToken>()));
        }

        [Fact]
        public async Task GetGraphAsync_WhenValid_AppliesAutomaticExpensesThenReturnsHandlerResult()
        {
            var projectionDate = new DateOnly(2026, 2, 1);
            var start = new DateOnly(2026, 1, 1);
            var end = new DateOnly(2026, 3, 1);
            var expectedItems = new List<CategoryHistoryDto>()
            {
                new()
                {
                    Category = BudgetCategory.Bill,
                    Projected = [new() { Date = projectionDate, Amount = 10M }],
                    Actual = [new() { Date = start, Amount = 12M }],
                    ActualByName = [new() { Name = Guid.NewGuid().ToString(), Actual = [new() { Date = start, Amount = 12M }] }]
                },
                new()
                {
                    Category = BudgetCategory.Resource,
                    Projected = [new() { Date = projectionDate, Amount = 100M }],
                    Actual = [new() { Date = start, Amount = 90M }]
                }
            };
            _historyHandler.GetAsync(projectionDate, start, end, Arg.Any<CancellationToken>()).Returns(expectedItems);

            var result = await _controller.GetGraphAsync(projectionDate, start, end, CancellationToken.None);
            var returnedItems = Assert.IsType<List<CategoryHistoryDto>>(Assert.IsType<OkObjectResult>(result).Value);

            Assert.Multiple(
                () => Assert.Equivalent(expectedItems, returnedItems, strict: true),
                () => Received.InOrder(() =>
                {
                    _expenseHandler.ApplyAutomaticExpensesAsync(Arg.Any<CancellationToken>());
                    _historyHandler.GetAsync(projectionDate, start, end, Arg.Any<CancellationToken>());
                }));
        }


    }
}
