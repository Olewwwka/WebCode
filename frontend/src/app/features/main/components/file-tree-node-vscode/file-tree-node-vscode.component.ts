import { Component, EventEmitter, Input, OnChanges, Output, SimpleChanges, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FileTreeDto, FileMetadataDto } from '../../models/file.dto';
import { ParticipantDto } from '../../models/collaboration.dto';
import { FileService } from '../../services/file.service';
import { TuiAlertService } from '@taiga-ui/core';

@Component({
  selector: 'app-file-tree-node-vscode',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './file-tree-node-vscode.component.html',
  styleUrl: './file-tree-node-vscode.component.scss',
})
export class FileTreeNodeVscodeComponent implements OnChanges {
  @Input() node!: FileTreeDto;
  @Input() projectId!: string;
  @Input() canDelete: boolean = false;
  @Input() canCreate: boolean = false;
  @Input() level: number = 0;
  @Input() presenceByFile: Record<string, ParticipantDto[]> = {};
  @Input() selectedFileId: string | null = null;
  @Input() forceExpanded: boolean = false;
  @Input() collapseVersion: number = 0;

  @Output() fileDeleted = new EventEmitter<void>();
  @Output() createFile = new EventEmitter<FileTreeDto | null>();
  @Output() fileSelected = new EventEmitter<FileMetadataDto>();
  @Output() contextMenu = new EventEmitter<{ node: FileTreeDto | null; x: number; y: number }>();

  expanded = signal<boolean>(false);

  constructor(
    private fileService: FileService,
    private alerts: TuiAlertService
  ) {}

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['collapseVersion'] && !changes['collapseVersion'].firstChange) {
      this.expanded.set(false);
    }
  }

  presence(): ParticipantDto[] {
    return this.presenceByFile[this.node.id] || [];
  }

  presenceTooltip(): string {
    return this.presence()
      .map(p => p.name)
      .join(', ');
  }

  hasChildren(): boolean {
    return (this.node.children?.length ?? 0) > 0;
  }

  isExpanded(): boolean {
    return this.forceExpanded || this.expanded();
  }

  isSelected(): boolean {
    return !this.hasChildren() && this.selectedFileId === this.node.id;
  }

  toggleExpand(): void {
    if (this.hasChildren()) {
      this.expanded.update(value => !value);
    }
  }

  selectFile(): void {
    if (this.hasChildren()) {
      return;
    }

    this.fileService.getProjectFiles(this.projectId, { path: this.node.filePath, size: 1 }).subscribe({
      next: result => {
        if (result.items.length > 0) {
          this.fileSelected.emit(result.items[0]);
        }
      },
      error: error => {
        console.error('Error getting file metadata:', error);
      },
    });
  }

  onRightClick(event: MouseEvent): void {
    event.preventDefault();
    event.stopPropagation();
    this.contextMenu.emit({
      node: this.node,
      x: event.clientX,
      y: event.clientY,
    });
  }

  onCreateFile(event: Event): void {
    event.stopPropagation();
    this.createFile.emit(this.hasChildren() ? this.node : null);
  }

  downloadFile(): void {
    this.fileService.getProjectFiles(this.projectId, { path: this.node.filePath, size: 1 }).subscribe({
      next: result => {
        if (!result.items.length) {
          return;
        }

        this.fileService.getFileDownloadUrl(this.projectId, result.items[0].id).subscribe({
          next: downloadUrl => window.open(downloadUrl.downloadUrl, '_blank'),
          error: error => {
            console.error('Error getting download URL:', error);
            this.alerts.open('Ошибка получения ссылки для скачивания', { label: 'Ошибка' }).subscribe();
          },
        });
      },
      error: error => console.error('Error getting file metadata:', error),
    });
  }

  deleteFile(): void {
    if (!confirm(`Вы уверены, что хотите удалить "${this.node.fileName}"?`)) {
      return;
    }

    this.fileService.getProjectFiles(this.projectId, { path: this.node.filePath, size: 1 }).subscribe({
      next: result => {
        if (!result.items.length) {
          return;
        }

        this.fileService.deleteFile(this.projectId, result.items[0].id, false).subscribe({
          next: () => {
            this.alerts.open('Файл успешно удален', { label: 'Успех' }).subscribe();
            this.fileDeleted.emit();
          },
          error: error => {
            console.error('Error deleting file:', error);
            this.alerts.open(error.error?.message || 'Ошибка при удалении файла', { label: 'Ошибка' }).subscribe();
          },
        });
      },
      error: error => console.error('Error getting file metadata:', error),
    });
  }

  formatFileSize(bytes: number): string {
    return this.fileService.formatFileSize(bytes);
  }

  getFileIcon(fileName?: string): string {
    if (!fileName) return 'file';

    const lowerFileName = fileName.toLowerCase();
    const extension = lowerFileName.split('.').pop() || '';
    const specialFiles: Record<string, string> = {
      dockerfile: 'docker',
      makefile: 'make',
      readme: 'readme',
      license: 'license',
      '.gitignore': 'git',
    };
    const iconMap: Record<string, string> = {
      cs: 'C#',
      csproj: 'C#',
      sln: 'SLN',
      js: 'JS',
      jsx: 'JSX',
      ts: 'TS',
      tsx: 'TSX',
      py: 'PY',
      java: 'JAVA',
      cpp: 'C++',
      c: 'C',
      h: 'H',
      go: 'GO',
      rs: 'RS',
      json: 'JSON',
      html: 'HTML',
      css: 'CSS',
      scss: 'SCSS',
      md: 'MD',
      yaml: 'YML',
      yml: 'YML',
      xml: 'XML',
      sql: 'SQL',
      txt: 'TXT',
      png: 'IMG',
      jpg: 'IMG',
      jpeg: 'IMG',
      svg: 'SVG',
      pdf: 'PDF',
      zip: 'ZIP',
    };

    return specialFiles[lowerFileName] || iconMap[extension] || 'file';
  }
}
