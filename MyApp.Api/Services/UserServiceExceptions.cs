namespace MyApp.Api.Services;

public sealed class UserAlreadyExistsException : Exception
{
}

public sealed class InvalidCredentialsException : Exception
{
}

public sealed class UserLockedOutException : Exception
{
}

public sealed class UserNotFoundException : Exception
{
}
