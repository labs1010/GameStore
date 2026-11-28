namespace Catalog.Domain;
public class DomainException(string message) : Exception(message) { }
public class EntityNotFoundException(string message) : Exception(message) { }
public class ConflictException(string message) : Exception(message) { }
