namespace FileService.Core.Constants;

public static class ValidationConstants
{
    public const int MaxFileNameLength = 500;
    public const int MaxFilePathLength = 1000;
    public const int MaxFileTypeLength = 100;
    
    public const long DefaultMaxFileSize = 104857600; 
    
    public const int PresignedUrlExpirationMinutes = 15;
    public const int DownloadUrlExpirationSeconds = 60;
    
    
    public static readonly char[] InvalidFileNameChars = { '<', '>', ':', '"', '/', '\\', '|', '?', '*' };
}


