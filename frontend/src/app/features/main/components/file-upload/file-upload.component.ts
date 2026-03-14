import { Component, Input, Output, EventEmitter, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FileService } from '../../services/file.service';
import { GenerateUploadUrlRequest, CompleteFileUploadRequest } from '../../models/file.dto';
import { TuiAlertService } from '@taiga-ui/core';

@Component({
  selector: 'app-file-upload',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './file-upload.component.html',
  styleUrl: './file-upload.component.scss'
})
export class FileUploadComponent {
  @Input() projectId!: string;
  @Input() currentPath: string = '';
  @Output() fileUploaded = new EventEmitter<void>();

  isUploading = signal<boolean>(false);
  uploadProgress = signal<number>(0);
  selectedFile: File | null = null;

  constructor(
    private fileService: FileService,
    private alerts: TuiAlertService
  ) {}

  onFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    if (input.files && input.files.length > 0) {
      this.selectedFile = input.files[0];
    }
  }

  uploadFile(): void {
    if (!this.selectedFile) {
      this.alerts.open('Выберите файл для загрузки', { label: 'Ошибка' }).subscribe();
      return;
    }

    this.isUploading.set(true);
    this.uploadProgress.set(0);

    
    const filePath = this.currentPath 
      ? `${this.currentPath}/${this.selectedFile.name}`
      : this.selectedFile.name;

    
    const fileType = this.getFileType(this.selectedFile.name);

    
    const request: GenerateUploadUrlRequest = {
      fileName: this.selectedFile.name,
      filePath: filePath,
      fileSize: this.selectedFile.size,
      fileType: fileType,
      contentType: this.selectedFile.type || 'application/octet-stream'
    };

    this.fileService.generateUploadUrl(this.projectId, request)
      .subscribe({
        next: (presignedUrl) => {
          
          this.fileService.uploadFileToMinIO(presignedUrl.uploadUrl, this.selectedFile!)
            .subscribe({
              next: () => {
                
                const completeRequest: CompleteFileUploadRequest = {
                  minIOObjectName: `projects/${this.projectId}/files/${filePath}`,
                  fileSize: this.selectedFile!.size,
                  fileType: fileType
                };

                this.fileService.completeFileUpload(
                  this.projectId,
                  presignedUrl.fileId,
                  completeRequest
                ).subscribe({
                  next: () => {
                    this.alerts.open('Файл успешно загружен', { label: 'Успех' }).subscribe();
                    this.isUploading.set(false);
                    this.uploadProgress.set(0);
                    this.selectedFile = null;
                    
                    const fileInput = document.getElementById('file-input') as HTMLInputElement;
                    if (fileInput) {
                      fileInput.value = '';
                    }
                    this.fileUploaded.emit();
                  },
                  error: (error) => {
                    console.error('Error completing upload:', error);
                    this.alerts.open(
                      error.error?.message || 'Ошибка при завершении загрузки',
                      { label: 'Ошибка' }
                    ).subscribe();
                    this.isUploading.set(false);
                  }
                });
              },
              error: (error) => {
                console.error('Error uploading to MinIO:', error);
                this.alerts.open(
                  'Ошибка при загрузке файла на сервер',
                  { label: 'Ошибка' }
                ).subscribe();
                this.isUploading.set(false);
              }
            });
        },
        error: (error) => {
          console.error('Error generating upload URL:', error);
          this.alerts.open(
            error.error?.message || 'Ошибка при получении URL для загрузки',
            { label: 'Ошибка' }
          ).subscribe();
          this.isUploading.set(false);
        }
      });
  }

  cancelUpload(): void {
    this.selectedFile = null;
    this.isUploading.set(false);
    this.uploadProgress.set(0);
    const fileInput = document.getElementById('file-input') as HTMLInputElement;
    if (fileInput) {
      fileInput.value = '';
    }
  }

  getFileType(fileName: string): string | undefined {
    const extension = fileName.split('.').pop()?.toLowerCase();
    if (!extension) return undefined;

    const typeMap: { [key: string]: string } = {
      'jpg': 'image/jpeg',
      'jpeg': 'image/jpeg',
      'png': 'image/png',
      'gif': 'image/gif',
      'pdf': 'application/pdf',
      'doc': 'application/msword',
      'docx': 'application/vnd.openxmlformats-officedocument.wordprocessingml.document',
      'xls': 'application/vnd.ms-excel',
      'xlsx': 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet',
      'zip': 'application/zip',
      'txt': 'text/plain',
      'cs': 'text/x-csharp',
      'js': 'text/javascript',
      'ts': 'text/typescript',
      'html': 'text/html',
      'css': 'text/css'
    };

    return typeMap[extension];
  }

  formatFileSize(bytes: number): string {
    return this.fileService.formatFileSize(bytes);
  }
}

