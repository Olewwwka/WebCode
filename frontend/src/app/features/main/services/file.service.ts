import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable, catchError, of } from 'rxjs';
import { 
  FileMetadataDto, 
  PresignedUrlDto, 
  DownloadUrlDto, 
  FileTreeDto,
  GenerateUploadUrlRequest,
  CompleteFileUploadRequest,
  RenameFileRequest,
  MoveFileRequest,
  GetProjectFilesFilters
} from '../models/file.dto';
import { PagedResultDto } from '../models/project.dto';

@Injectable({
  providedIn: 'root'
})
export class FileService {
  private readonly API_URL = 'http://localhost:5000/api/v1'; 

  constructor(private http: HttpClient) {}

  
  generateUploadUrl(projectId: string, request: GenerateUploadUrlRequest): Observable<PresignedUrlDto> {
    return this.http.post<PresignedUrlDto>(
      `${this.API_URL}/projects/${projectId}/files/upload-url`,
      request
    ).pipe(
      catchError(error => {
        console.error('Error generating upload URL:', error);
        throw error;
      })
    );
  }

  
  completeFileUpload(
    projectId: string, 
    fileId: string, 
    request: CompleteFileUploadRequest
  ): Observable<FileMetadataDto> {
    return this.http.post<FileMetadataDto>(
      `${this.API_URL}/projects/${projectId}/files/${fileId}/complete`,
      request
    ).pipe(
      catchError(error => {
        console.error('Error completing file upload:', error);
        throw error;
      })
    );
  }

  
  getFileDownloadUrl(
    projectId: string, 
    fileId: string, 
    expiresIn: number = 60
  ): Observable<DownloadUrlDto> {
    const params = new HttpParams().set('expiresIn', expiresIn.toString());
    return this.http.get<DownloadUrlDto>(
      `${this.API_URL}/projects/${projectId}/files/${fileId}/download-url`,
      { params }
    ).pipe(
      catchError(error => {
        console.error('Error getting download URL:', error);
        throw error;
      })
    );
  }

  
  getFileMetadata(projectId: string, fileId: string): Observable<FileMetadataDto> {
    return this.http.get<FileMetadataDto>(
      `${this.API_URL}/projects/${projectId}/files/${fileId}`
    ).pipe(
      catchError(error => {
        console.error('Error getting file metadata:', error);
        throw error;
      })
    );
  }

  
  getProjectFiles(
    projectId: string, 
    filters: GetProjectFilesFilters = {}
  ): Observable<PagedResultDto<FileMetadataDto>> {
    let params = new HttpParams();
    
    if (filters.path) {
      params = params.set('path', filters.path);
    }
    if (filters.includeDeleted !== undefined) {
      params = params.set('includeDeleted', filters.includeDeleted.toString());
    }
    if (filters.page) {
      params = params.set('page', filters.page.toString());
    }
    if (filters.size) {
      params = params.set('size', filters.size.toString());
    }

    return this.http.get<PagedResultDto<FileMetadataDto>>(
      `${this.API_URL}/projects/${projectId}/files`,
      { params }
    ).pipe(
      catchError(error => {
        console.error('Error getting project files:', error);
        return of({
          items: [],
          totalCount: 0,
          page: 1,
          pageSize: 50,
          totalPages: 0,
          hasNextPage: false,
          hasPreviousPage: false
        });
      })
    );
  }

  
  getFileTree(projectId: string, rootPath?: string): Observable<FileTreeDto> {
    let params = new HttpParams();
    if (rootPath) {
      params = params.set('rootPath', rootPath);
    }

    return this.http.get<FileTreeDto>(
      `${this.API_URL}/projects/${projectId}/files/tree`,
      { params }
    ).pipe(
      catchError(error => {
        console.error('Error getting file tree:', error);
        throw error;
      })
    );
  }

  
  deleteFile(projectId: string, fileId: string, permanent: boolean = false): Observable<void> {
    const params = new HttpParams().set('permanent', permanent.toString());
    return this.http.delete<void>(
      `${this.API_URL}/projects/${projectId}/files/${fileId}`,
      { params }
    ).pipe(
      catchError(error => {
        console.error('Error deleting file:', error);
        throw error;
      })
    );
  }

  
  renameFile(projectId: string, fileId: string, request: RenameFileRequest): Observable<FileMetadataDto> {
    return this.http.patch<FileMetadataDto>(
      `${this.API_URL}/projects/${projectId}/files/${fileId}/rename`,
      request
    ).pipe(
      catchError(error => {
        console.error('Error renaming file:', error);
        throw error;
      })
    );
  }

  
  moveFile(projectId: string, fileId: string, request: MoveFileRequest): Observable<FileMetadataDto> {
    return this.http.patch<FileMetadataDto>(
      `${this.API_URL}/projects/${projectId}/files/${fileId}/move`,
      request
    ).pipe(
      catchError(error => {
        console.error('Error moving file:', error);
        throw error;
      })
    );
  }

  
  uploadFileToMinIO(presignedUrl: string, file: File): Observable<void> {
    return new Observable(observer => {
      const xhr = new XMLHttpRequest();
      
      xhr.upload.addEventListener('progress', (e) => {
        if (e.lengthComputable) {
          const percentComplete = (e.loaded / e.total) * 100;
          
        }
      });

      xhr.addEventListener('load', () => {
        if (xhr.status === 200 || xhr.status === 201 || xhr.status === 204) {
          observer.next();
          observer.complete();
        } else {
          observer.error(new Error(`Upload failed with status: ${xhr.status}`));
        }
      });

      xhr.addEventListener('error', () => {
        observer.error(new Error('Upload failed'));
      });

      xhr.addEventListener('abort', () => {
        observer.error(new Error('Upload aborted'));
      });

      xhr.open('PUT', presignedUrl);
      xhr.setRequestHeader('Content-Type', file.type || 'application/octet-stream');
      xhr.send(file);
    });
  }

  
  formatFileSize(bytes: number): string {
    if (bytes === 0) return '0 Bytes';
    const k = 1024;
    const sizes = ['Bytes', 'KB', 'MB', 'GB', 'TB'];
    const i = Math.floor(Math.log(bytes) / Math.log(k));
    return Math.round(bytes / Math.pow(k, i) * 100) / 100 + ' ' + sizes[i];
  }
}

