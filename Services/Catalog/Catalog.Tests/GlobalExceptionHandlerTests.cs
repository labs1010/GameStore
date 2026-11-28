using System.Text.Json;
using Catalog.Api;
using Catalog.Domain;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Xunit;
namespace Catalog.Tests;
public sealed class GlobalExceptionHandlerTests
{
    [Theory]
    [InlineData("missing", 404)]
    [InlineData("validation", 400)]
    [InlineData("conflict", 409)]
    [InlineData("domain", 409)]
    [InlineData("concurrency", 409)]
    [InlineData("unexpected", 500)]
    public async Task MapsAndRedacts(string kind, int status)
    {
        foreach (var environmentName in new[] { Environments.Production, Environments.Development })
        {
            const string secret = "sensitive-test-marker";
            Exception exception = kind switch {
                "missing" => new EntityNotFoundException(secret),
                "validation" => new ValidationException(new[] { new ValidationFailure("Name", secret) }),
                "conflict" => new ConflictException(secret),
                "domain" => new DomainException(secret),
                "concurrency" => new DbUpdateConcurrencyException(secret),
                _ => new InvalidOperationException(secret) };
            var env = Substitute.For<IHostEnvironment>(); env.EnvironmentName.Returns(environmentName);
            var logger = new RecordingLogger();
            using var services = new ServiceCollection().BuildServiceProvider();
            var context = new DefaultHttpContext { RequestServices = services };
            using var output = new MemoryStream(); context.Response.Body = output;
            var handler = new GlobalExceptionHandler(logger, env);
            Assert.True(await handler.TryHandleAsync(context, exception, default));
            Assert.Equal(status, context.Response.StatusCode);
            Assert.StartsWith("application/problem+json", context.Response.ContentType!);
            var json = System.Text.Encoding.UTF8.GetString(output.ToArray());
            Assert.DoesNotContain(secret, json); Assert.DoesNotContain(secret, Assert.Single(logger.Messages));
            using var doc = JsonDocument.Parse(json);
            Assert.Equal(status, doc.RootElement.GetProperty("status").GetInt32());
            Assert.Equal(environmentName == Environments.Development, doc.RootElement.TryGetProperty("exceptionType", out _));
            Assert.Equal(environmentName == Environments.Development, doc.RootElement.TryGetProperty("diagnosticFrames", out _));
            if (status == 400) Assert.True(doc.RootElement.GetProperty("errors").TryGetProperty("Name", out _));
        }
    }
    private sealed class RecordingLogger : ILogger<GlobalExceptionHandler>
    {
        public List<string> Messages { get; } = [];
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel level) => true;
        public void Log<TState>(LogLevel level, EventId id, TState state, Exception? error, Func<TState,Exception?,string> formatter)
            => Messages.Add(formatter(state,error));
    }
}
