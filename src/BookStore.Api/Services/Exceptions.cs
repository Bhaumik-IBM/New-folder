namespace BookStore.Api.Services;

/// <summary>Business rule violation → HTTP 400.</summary>
public class DomainException(string message) : Exception(message);

/// <summary>Resource missing (or not owned by caller) → HTTP 404.</summary>
public class NotFoundException(string message) : Exception(message);

/// <summary>State conflict → HTTP 409.</summary>
public class ConflictException(string message) : Exception(message);
