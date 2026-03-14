export interface FileMetadataDto {
  id: string;
  projectId: string;
  fileName: string;
  filePath: string;
  fileType?: string;
  fileSize: number;
  uploadedBy: string;
  uploadedAt: string;
  lastModifiedAt: string;
  parentDirectoryId?: string;
}

export interface PresignedUrlDto {
  uploadUrl: string;
  fileId: string;
  expiresAt: string;
}

export interface DownloadUrlDto {
  downloadUrl: string;
  expiresAt: string;
}

export interface FileTreeDto {
  id: string;
  fileName: string;
  filePath: string;
  fileType?: string;
  fileSize: number;
  children?: FileTreeDto[];
}

export interface GenerateUploadUrlRequest {
  fileName: string;
  filePath: string;
  fileSize: number;
  fileType?: string;
  contentType: string;
  overwrite?: boolean;
}

export interface CompleteFileUploadRequest {
  minIOObjectName: string;
  fileSize: number;
  fileType?: string;
  overwrite?: boolean;
}

export interface RenameFileRequest {
  newFileName: string;
}

export interface MoveFileRequest {
  newPath: string;
}

export interface GetProjectFilesFilters {
  path?: string;
  includeDeleted?: boolean;
  page?: number;
  size?: number;
}

