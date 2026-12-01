using FinancialTrackingAPI.Controllers;
using FinancialTrackingAPI.Interfaces;
using FinancialTrackingAPI.Models.DTOs;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using System;
using System.Collections.Generic;
using System.Text;

namespace FinancialTrackingAPITests.Controllers
{
    public class ResourcesControllerTests
    {
        private readonly IResourceHandler _resourceHandler = Substitute.For<IResourceHandler>();
        private readonly ResourcesController _controller;

        public ResourcesControllerTests()
        {
            _controller = new ResourcesController(_resourceHandler);
        }

        private static ResourceDto CreateResource() => new()
        {
            Id = Guid.NewGuid(),
            Name = Guid.NewGuid().ToString(),
            Income = 10M,
            CheckInDays = 30
        };

        private static ResourceStateDto CreateResourceState() => new()
        {
            Id = Guid.NewGuid(),
            Name = Guid.NewGuid().ToString(),
            Income = 10M,
            CheckInDays = 30,
            LastCheckin = new DateTime(2026, 1, 15),
            Amount = 100M
        };


        [Fact]
        public async Task CheckinAsync_WhenNotFound_ReturnsNotFound()
        {
            var id = Guid.NewGuid();
            _resourceHandler.ExistsAsync(id, Arg.Any<CancellationToken>()).Returns(false);

            var result = await _controller.CheckinAsync(id, 100M, CancellationToken.None);

            Assert.Multiple(
                () => Assert.IsType<NotFoundResult>(result),
                () => _resourceHandler.DidNotReceiveWithAnyArgs().CheckInAsync(default, default, default));
        }

        [Fact]
        public async Task CheckinAsync_WhenPayloadValid_PassesToHandler()
        {
            var id = Guid.NewGuid();
            _resourceHandler.ExistsAsync(id, Arg.Any<CancellationToken>()).Returns(true);

            var result = await _controller.CheckinAsync(id, 100M, CancellationToken.None);

            Assert.Multiple(
                () => Assert.IsType<OkResult>(result),
                () => _resourceHandler.Received(1).CheckInAsync(id, 100M, Arg.Any<CancellationToken>()));
        }


        [Fact]
        public async Task GetCheckinReadyAsync_ReturnsHandlerResult()
        {
            var expectedItems = new List<ResourceStateDto>() { CreateResourceState(), CreateResourceState() };
            _resourceHandler.GetCheckinReadyAsync(Arg.Any<CancellationToken>()).Returns(expectedItems);

            var result = await _controller.GetCheckinReadyAsync(CancellationToken.None);
            var returnedItems = Assert.IsType<List<ResourceStateDto>>(Assert.IsType<OkObjectResult>(result).Value);

            Assert.Equivalent(expectedItems, returnedItems, strict: true);
        }

        [Fact]
        public async Task GetAllAsync_ReturnsHandlerResult()
        {
            var expectedItems = new List<ResourceStateDto>() { CreateResourceState(), CreateResourceState() };
            _resourceHandler.GetAllAsync(Arg.Any<CancellationToken>()).Returns(expectedItems);

            var result = await _controller.GetAllAsync(CancellationToken.None);
            var returnedItems = Assert.IsType<List<ResourceStateDto>>(Assert.IsType<OkObjectResult>(result).Value);

            Assert.Equivalent(expectedItems, returnedItems, strict: true);
        }


        [Fact]
        public async Task AddAsync_WhenPayloadValid_PassesToHandler()
        {
            var resource = CreateResource();
            var expectedId = Guid.NewGuid();
            _resourceHandler.AddAsync(resource, Arg.Any<CancellationToken>()).Returns(expectedId);

            var result = await _controller.AddAsync(resource, CancellationToken.None);
            var returnedId = Assert.IsType<Guid>(Assert.IsType<OkObjectResult>(result).Value);

            Assert.Multiple(
                () => Assert.Equal(expectedId, returnedId),
                () => _resourceHandler.Received(1).AddAsync(resource, Arg.Any<CancellationToken>()));
        }


        [Fact]
        public async Task UpdateAsync_WhenNotFound_ReturnsNotFound()
        {
            var resource = CreateResource();
            _resourceHandler.ExistsAsync(resource.Id, Arg.Any<CancellationToken>()).Returns(false);

            var result = await _controller.UpdateAsync(resource, CancellationToken.None);

            Assert.Multiple(
                () => Assert.IsType<NotFoundResult>(result),
                () => _resourceHandler.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default));
        }

        [Fact]
        public async Task UpdateAsync_WhenPayloadValid_PassesToHandler()
        {
            var resource = CreateResource();
            _resourceHandler.ExistsAsync(resource.Id, Arg.Any<CancellationToken>()).Returns(true);

            var result = await _controller.UpdateAsync(resource, CancellationToken.None);

            Assert.Multiple(
                () => Assert.IsType<OkResult>(result),
                () => _resourceHandler.Received(1).UpdateAsync(resource, Arg.Any<CancellationToken>()));
        }


        [Fact]
        public async Task DeleteAsync_WhenNotFound_ReturnsNotFound()
        {
            var id = Guid.NewGuid();
            _resourceHandler.ExistsAsync(id, Arg.Any<CancellationToken>()).Returns(false);

            var result = await _controller.DeleteAsync(id, CancellationToken.None);

            Assert.Multiple(
                () => Assert.IsType<NotFoundResult>(result),
                () => _resourceHandler.DidNotReceiveWithAnyArgs().DeleteAsync(default, default));
        }

        [Fact]
        public async Task DeleteAsync_WhenPayloadValid_PassesToHandler()
        {
            var id = Guid.NewGuid();
            _resourceHandler.ExistsAsync(id, Arg.Any<CancellationToken>()).Returns(true);

            var result = await _controller.DeleteAsync(id, CancellationToken.None);

            Assert.Multiple(
                () => Assert.IsType<OkResult>(result),
                () => _resourceHandler.Received(1).DeleteAsync(id, Arg.Any<CancellationToken>()));
        }


    }
}
