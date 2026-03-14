import { Component, Input, signal, OnInit, OnDestroy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Subject, takeUntil } from 'rxjs';
import { FileService } from '../../services/file.service';
import { FileMetadataDto, FileTreeDto } from '../../models/file.dto';
import { TuiAlertService } from '@taiga-ui/core';
import { FileUploadComponent } from '../file-upload/file-upload.component';
import { FileTreeNodeComponent } from '../file-tree-node/file-tree-node.component';
import { ChatComponent } from '../chat/chat.component';

@Component({
  selector: 'app-project-files',
  standalone: true,
  imports: [CommonModule, FormsModule, FileUploadComponent, FileTreeNodeComponent, ChatComponent],
  templateUrl: './project-files.component.html',
  styleUrl: './project-files.component.scss'
})
export class ProjectFilesComponent implements OnInit, OnDestroy {
  @Input() projectId!: string;
  @Input() canUpload: boolean = false;
  @Input() canDelete: boolean = false;

  files = signal<FileMetadataDto[]>([]);
  fileTree = signal<FileTreeDto | null>(null);
  isLoading = signal<boolean>(false);
  currentPath = signal<string>('');
  viewMode: 'list' | 'tree' = 'list';
  
  private destroy$ = new Subject<void>();

  constructor(
    private fileService: FileService,
    private alerts: TuiAlertService
  ) {}

  ngOnInit(): void {
    this.loadFiles();
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  loadFiles(): void {
    this.isLoading.set(true);
    const filters = {
      path: this.currentPath() || undefined,
      page: 1,
      size: 100
    };

    this.fileService.getProjectFiles(this.projectId, filters)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (result) => {
          this.files.set(result.items);
          this.isLoading.set(false);
        },
        error: (error) => {
          console.error('Error loading files:', error);
          this.alerts.open('Ошибка загрузки файлов', { label: 'Ошибка' }).subscribe();
          this.isLoading.set(false);
        }
      });
  }

  loadFileTree(): void {
    this.isLoading.set(true);
    this.fileService.getFileTree(this.projectId, this.currentPath() || undefined)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (tree) => {
          this.fileTree.set(tree);
          this.isLoading.set(false);
        },
        error: (error) => {
          console.error('Error loading file tree:', error);
          this.alerts.open('Ошибка загрузки дерева файлов', { label: 'Ошибка' }).subscribe();
          this.isLoading.set(false);
        }
      });
  }

  switchView(mode: 'list' | 'tree'): void {
    this.viewMode = mode;
    if (mode === 'tree') {
      this.loadFileTree();
    } else {
      this.loadFiles();
    }
  }

  navigateToPath(path: string): void {
    this.currentPath.set(path);
    if (this.viewMode === 'list') {
      this.loadFiles();
    } else {
      this.loadFileTree();
    }
  }

  navigateUp(): void {
    const current = this.currentPath();
    if (!current) return;
    
    const parts = current.split('/').filter(p => p);
    parts.pop();
    const newPath = parts.length > 0 ? parts.join('/') : '';
    this.navigateToPath(newPath);
  }

  downloadFile(file: FileMetadataDto): void {
    this.fileService.getFileDownloadUrl(this.projectId, file.id)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (result) => {
          window.open(result.downloadUrl, '_blank');
        },
        error: (error) => {
          console.error('Error getting download URL:', error);
          this.alerts.open('Ошибка получения ссылки для скачивания', { label: 'Ошибка' }).subscribe();
        }
      });
  }

  deleteFile(file: FileMetadataDto): void {
    if (!confirm(`Вы уверены, что хотите удалить файл "${file.fileName}"?`)) {
      return;
    }

    this.fileService.deleteFile(this.projectId, file.id, false)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: () => {
          this.alerts.open('Файл успешно удален', { label: 'Успех' }).subscribe();
          this.loadFiles();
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

  onFileUploaded(): void {
    this.loadFiles();
    if (this.viewMode === 'tree') {
      this.loadFileTree();
    }
  }

  formatFileSize(bytes: number): string {
    return this.fileService.formatFileSize(bytes);
  }

  formatDate(dateString: string): string {
    return new Date(dateString).toLocaleString('ru-RU');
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

