using FinancialTrackingAPI.Controllers;
using FinancialTrackingAPI.Interfaces;
using FinancialTrackingAPI.Models;
using FinancialTrackingAPI.Models.DTOs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using NSubstitute;
using System;
using System.Collections.Generic;
using System.Text;

namespace FinancialTrackingAPITests.Controllers
{
    public class ExpensesControllerTests
    {
        private readonly IExpenseHandler _expenseHandler = Substitute.For<IExpenseHandler>();
        private readonly ExpensesController _controller;

        public ExpensesControllerTests()
        {
            _controller = new ExpensesController(_expenseHandler);
        }

        private static ExpenseEntryDto CreateEntry() => new()
        {
            Id = Guid.NewGuid(),
            Category = BudgetCategory.Bill,
            Name = Guid.NewGuid().ToString(),
            Description = Guid.NewGuid().ToString(),
            Amount = 10M,
            EntryDate = new DateOnly(2026, 1, 15)
        };


        [Fact]
        public async Task SearchAsync_WithNoCriteria_ReturnsBadRequest()
        {
            var result = await _controller.SearchAsync(null, null, null, null, null, CancellationToken.None);
            var error = Assert.IsType<ModelValidationResult>(Assert.IsType<BadRequestObjectResult>(result).Value);

            Assert.Multiple(
                () => Assert.Equal(string.Empty, error.MemberName),
                () => _expenseHandler.DidNotReceiveWithAnyArgs().ApplyAutomaticExpensesAsync(default),
                () => _expenseHandler.DidNotReceiveWithAnyArgs().SearchAsync(default, default, default, default, default, default));
        }

        [Fact]
        public async Task SearchAsync_WithStartAfterEnd_ReturnsBadRequest()
        {
            var result = await _controller.SearchAsync(null, new DateOnly(2026, 2, 1), new DateOnly(2026, 1, 1), null, null, CancellationToken.None);
            var error = Assert.IsType<ModelValidationResult>(Assert.IsType<BadRequestObjectResult>(result).Value);

            Assert.Multiple(
                () => Assert.Equal("start", error.MemberName),
                () => _expenseHandler.DidNotReceiveWithAnyArgs().ApplyAutomaticExpensesAsync(default),
                () => _expenseHandler.DidNotReceiveWithAnyArgs().SearchAsync(default, default, default, default, default, default));
        }

        [Theory]
        [InlineData("id")]
        [InlineData("start")]
        [InlineData("end")]
        [InlineData("category")]
        [InlineData("name")]
        public async Task SearchAsync_WithSingleCriterion_PassesToHandler(string criterion)
        {
            Guid? id = criterion == "id" ? Guid.NewGuid() : null;
            DateOnly? start = criterion == "start" ? new DateOnly(2026, 1, 1) : null;
            DateOnly? end = criterion == "end" ? new DateOnly(2026, 2, 1) : null;
            BudgetCategory? category = criterion == "category" ? BudgetCategory.Subscription : null;
            string? name = criterion == "name" ? Guid.NewGuid().ToString() : null;

            var result = await _controller.SearchAsync(id, start, end, category, name, CancellationToken.None);

            Assert.Multiple(
                () => Assert.IsType<OkObjectResult>(result),
                () => _expenseHandler.Received(1).SearchAsync(id, start, end, category, name, Arg.Any<CancellationToken>()));
        }

        [Fact]
        public async Task SearchAsync_WhenValid_AppliesAutomaticExpensesThenReturnsHandlerResult()
        {
            var id = Guid.NewGuid();
            var start = new DateOnly(2026, 1, 1);
            var end = new DateOnly(2026, 2, 1);
            var name = Guid.NewGuid().ToString();
            var expectedItems = new List<ExpenseEntryDto>() { CreateEntry(), CreateEntry() };
            _expenseHandler.SearchAsync(id, start, end, BudgetCategory.Bill, name, Arg.Any<CancellationToken>()).Returns(expectedItems);

            var result = await _controller.SearchAsync(id, start, end, BudgetCategory.Bill, name, CancellationToken.None);
            var returnedItems = Assert.IsType<List<ExpenseEntryDto>>(Assert.IsType<OkObjectResult>(result).Value);

            Assert.Multiple(
                () => Assert.Equivalent(expectedItems, returnedItems, strict: true),
                () => Received.InOrder(() =>
                {
                    _expenseHandler.ApplyAutomaticExpensesAsync(Arg.Any<CancellationToken>());
                    _expenseHandler.SearchAsync(id, start, end, BudgetCategory.Bill, name, Arg.Any<CancellationToken>());
                }));
        }


        [Fact]
        public async Task BulkAddAsync_PassesToHandlerAndReturnsHandlerResult()
        {
            var entries = new List<ExpenseEntryDto>() { CreateEntry(), CreateEntry() };
            var expectedItems = new List<ExpenseEntryDto>() { CreateEntry(), CreateEntry() };
            _expenseHandler.BulkAddAsync(entries, Arg.Any<CancellationToken>()).Returns(expectedItems);

            var result = await _controller.BulkAddAsync(entries, CancellationToken.None);
            var returnedItems = Assert.IsType<List<ExpenseEntryDto>>(Assert.IsType<OkObjectResult>(result).Value);

            Assert.Multiple(
                () => Assert.Equivalent(expectedItems, returnedItems, strict: true),
                () => _expenseHandler.Received(1).BulkAddAsync(entries, Arg.Any<CancellationToken>()));
        }


        [Fact]
        public async Task UpdateAsync_WhenNotFound_ReturnsNotFound()
        {
            var entry = CreateEntry();
            _expenseHandler.ExistsAsync(entry.Id, Arg.Any<CancellationToken>()).Returns(false);

            var result = await _controller.UpdateAsync(entry, CancellationToken.None);

            Assert.Multiple(
                () => Assert.IsType<NotFoundResult>(result),
                () => _expenseHandler.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default));
        }

        [Fact]
        public async Task UpdateAsync_WhenPayloadValid_PassesToHandler()
        {
            var entry = CreateEntry();
            _expenseHandler.ExistsAsync(entry.Id, Arg.Any<CancellationToken>()).Returns(true);

            var result = await _controller.UpdateAsync(entry, CancellationToken.None);

            Assert.Multiple(
                () => Assert.IsType<OkResult>(result),
                () => _expenseHandler.Received(1).UpdateAsync(entry, Arg.Any<CancellationToken>()));
        }


        [Fact]
        public async Task DeleteAsync_WhenNotFound_ReturnsNotFound()
        {
            var id = Guid.NewGuid();
            _expenseHandler.ExistsAsync(id, Arg.Any<CancellationToken>()).Returns(false);

            var result = await _controller.DeleteAsync(id, CancellationToken.None);

            Assert.Multiple(
                () => Assert.IsType<NotFoundResult>(result),
                () => _expenseHandler.DidNotReceiveWithAnyArgs().DeleteAsync(default, default));
        }

        [Fact]
        public async Task DeleteAsync_WhenPayloadValid_PassesToHandler()
        {
            var id = Guid.NewGuid();
            _expenseHandler.ExistsAsync(id, Arg.Any<CancellationToken>()).Returns(true);

            var result = await _controller.DeleteAsync(id, CancellationToken.None);

            Assert.Multiple(
                () => Assert.IsType<OkResult>(result),
                () => _expenseHandler.Received(1).DeleteAsync(id, Arg.Any<CancellationToken>()));
        }


    }
}
