namespace Syrinxia.Workers.Handlers;

public sealed class JobFailedException(string message) : Exception(message);
