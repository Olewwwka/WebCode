import { Component, Input, Output, EventEmitter } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FileTreeDto } from '../../models/file.dto';
import { FileService } from '../../services/file.service';
import { TuiAlertService } from '@taiga-ui/core';

@Component({
  selector: 'app-file-tree-node',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './file-tree-node.component.html',
  styleUrl: './file-tree-node.component.scss'
})
export class FileTreeNodeComponent {
  @Input() node!: FileTreeDto;
  @Input() projectId!: string;
  @Input() canDelete: boolean = false;
  @Input() level: number = 0;
  @Output() fileDeleted = new EventEmitter<void>();

  expanded = false;

  constructor(
    private fileService: FileService,
    private alerts: TuiAlertService
  ) {}

  toggleExpand(): void {
    if (this.hasChildren()) {
      this.expanded = !this.expanded;
    }
  }

  hasChildren(): boolean {
    return (this.node.children?.length ?? 0) > 0;
  }

  downloadFile(): void {
    
    
    this.fileService.getProjectFiles(this.projectId, { path: this.node.filePath, size: 1 })
      .subscribe({
        next: (result) => {
          if (result.items.length > 0) {
            const file = result.items[0];
            this.fileService.getFileDownloadUrl(this.projectId, file.id)
              .subscribe({
                next: (downloadUrl) => {
                  window.open(downloadUrl.downloadUrl, '_blank');
                },
                error: (error) => {
                  console.error('Error getting download URL:', error);
                  this.alerts.open('Ошибка получения ссылки для скачивания', { label: 'Ошибка' }).subscribe();
                }
              });
          }
        },
        error: (error) => {
          console.error('Error getting file metadata:', error);
        }
      });
  }

  deleteFile(): void {
    if (!confirm(`Вы уверены, что хотите удалить "${this.node.fileName}"?`)) {
      return;
    }

    
    this.fileService.getProjectFiles(this.projectId, { path: this.node.filePath, size: 1 })
      .subscribe({
        next: (result) => {
          if (result.items.length > 0) {
            const file = result.items[0];
            this.fileService.deleteFile(this.projectId, file.id, false)
              .subscribe({
                next: () => {
                  this.alerts.open('Файл успешно удален', { label: 'Успех' }).subscribe();
                  this.fileDeleted.emit();
                },
                error: (error) => {
                  console.error('Error deleting file:', error);
                  this.alerts.open(
                    error.error?.message || 'Ошибка при удалении файла',
                    { label: 'Ошибка' }
                  ).subscribe();
                }
              });
          }
        },
        error: (error) => {
          console.error('Error getting file metadata:', error);
        }
      });
  }

  formatFileSize(bytes: number): string {
    return this.fileService.formatFileSize(bytes);
  }

  getFileIcon(fileType?: string): string {
    if (!fileType) return '📄';
    
    const type = fileType.toLowerCase();
    if (type.startsWith('image/')) return '🖼️';
    if (type.startsWith('video/')) return '🎥';
    if (type.startsWith('audio/')) return '🎵';
    if (type.includes('pdf')) return '📕';
    if (type.includes('word') || type.includes('document')) return '📝';
    if (type.includes('excel') || type.includes('spreadsheet')) return '📊';
    if (type.includes('zip') || type.includes('archive')) return '📦';
    if (type.includes('code') || type.includes('text')) return '💻';
    return '📄';
  }
}

