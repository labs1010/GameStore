namespace Orders.Domain;

public abstract class DomainException(string message) : Exception(message) { }
public sealed class NotFoundException(string message) : DomainException(message) { }
public sealed class BusinessConflictException(string message) : DomainException(message) { }
public sealed class ValidationException(string message) : DomainException(message) { }
