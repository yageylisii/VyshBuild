namespace FileStoringService.UseCases.Storage;

public sealed class FileMetadataNotSavedException(Exception innerException)
    : Exception("Не удалось сохранить сведения о файле до фиксации транзакции.", innerException);
