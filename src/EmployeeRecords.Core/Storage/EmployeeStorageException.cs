namespace EmployeeRecords.Core.Storage;

public sealed class EmployeeStorageException(string message, Exception? innerException = null)
    : Exception(message, innerException);
