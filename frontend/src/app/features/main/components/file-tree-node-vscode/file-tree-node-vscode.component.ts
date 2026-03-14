import { Component, Input, Output, EventEmitter, signal } from '@angular/core';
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
  styleUrl: './file-tree-node-vscode.component.scss'
})
export class FileTreeNodeVscodeComponent {
  @Input() node!: FileTreeDto;
  @Input() projectId!: string;
  @Input() canDelete: boolean = false;
  @Input() canCreate: boolean = false;
  @Input() level: number = 0;
  @Input() presenceByFile: Record<string, ParticipantDto[]> = {};
  @Output() fileDeleted = new EventEmitter<void>();
  @Output() createFile = new EventEmitter<FileTreeDto | null>();
  @Output() fileSelected = new EventEmitter<FileMetadataDto>();
  @Output() contextMenu = new EventEmitter<{ node: FileTreeDto | null; x: number; y: number }>();

  expanded = signal<boolean>(false);
  isHovered = signal<boolean>(false);

  constructor(
    private fileService: FileService,
    private alerts: TuiAlertService
  ) {}

  presence(): ParticipantDto[] {
    return this.presenceByFile[this.node.id] || [];
  }

  presenceTooltip(): string {
    return this.presence().map(p => p.name).join(', ');
  }

  hasChildren(): boolean {
    return (this.node.children?.length ?? 0) > 0;
  }

  toggleExpand(): void {
    if (this.hasChildren()) {
      this.expanded.set(!this.expanded());
    }
  }

  selectFile(): void {
    if (!this.hasChildren()) {

      this.fileService.getProjectFiles(this.projectId, { path: this.node.filePath, size: 1 })
        .subscribe({
          next: (result) => {
            if (result.items.length > 0) {
              this.fileSelected.emit(result.items[0]);
            }
          },
          error: (error) => {
            console.error('Error getting file metadata:', error);
          }
        });
    }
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

  onRightClick(event: MouseEvent): void {
    event.preventDefault();
    event.stopPropagation();
    this.contextMenu.emit({
      node: this.node,
      x: event.clientX,
      y: event.clientY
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

  onCreateFile(event: Event): void {
    event.stopPropagation();
    this.createFile.emit(this.hasChildren() ? this.node : null);
  }

  formatFileSize(bytes: number): string {
    return this.fileService.formatFileSize(bytes);
  }

  getFileIcon(fileName?: string): string {
    if (!fileName) return '📄';


    const extension = fileName.split('.').pop()?.toLowerCase() || '';


    const iconMap: { [key: string]: string } = {

      'js': '📘', 'jsx': '📘', 'mjs': '📘', 'cjs': '📘',
      'ts': '📗', 'tsx': '📗',
      'py': '🐍', 'pyw': '🐍', 'pyc': '🐍',
      'java': '☕', 'class': '☕', 'jar': '☕',
      'cs': '🔷', 'csx': '🔷',
      'cpp': '⚙️', 'cxx': '⚙️', 'cc': '⚙️', 'c': '⚙️', 'h': '⚙️', 'hpp': '⚙️',
      'go': '🐹', 'mod': '🐹', 'sum': '🐹',
      'rs': '🦀',
      'php': '🐘',
      'rb': '💎',
      'swift': '🐦',
      'kt': '🔶', 'kts': '🔶',
      'scala': '🔺',
      'clj': '🟢', 'cljs': '🟢',
      'hs': '🔵',
      'elm': '🌳',
      'ex': '💜', 'exs': '💜',
      'erl': '🔴',
      'ml': '🟡', 'mli': '🟡',
      'fs': '🔵', 'fsx': '🔵', 'fsi': '🔵',
      'vb': '🔷', 'vbnet': '🔷',
      'dart': '🎯',
      'lua': '🌙',
      'r': '📊',
      'pl': '🐪', 'pm': '🐪',
      'sh': '💻', 'bash': '💻', 'zsh': '💻', 'fish': '💻',
      'ps1': '💻', 'psm1': '💻',
      'bat': '💻', 'cmd': '💻',
      'yaml': '📋', 'yml': '📋',
      'toml': '📋',
      'json': '📋', 'jsonc': '📋',
      'xml': '📋', 'xsd': '📋', 'xsl': '📋',
      'html': '🌐', 'htm': '🌐',
      'css': '🎨', 'scss': '🎨', 'sass': '🎨', 'less': '🎨',
      'md': '📝', 'markdown': '📝',
      'txt': '📄',
      'log': '📋',
      'sql': '🗄️',
      'dockerfile': '🐳',
      'makefile': '⚙️',
      'cmake': '⚙️',
      'gradle': '⚙️',
      'maven': '⚙️',
      'pom': '⚙️',
      'build': '⚙️',
      'config': '⚙️',
      'ini': '⚙️',
      'conf': '⚙️',
      'properties': '⚙️',
      'env': '⚙️',
      'gitignore': '📁',
      'gitattributes': '📁',
      'gitmodules': '📁',
      'gitkeep': '📁',

      'csproj': '📦', 'sln': '📦', 'slnf': '📦',
      'package': '📦', 'package-lock': '📦', 'yarn': '📦', 'pnpm': '📦',
      'requirements': '📦', 'pipfile': '📦', 'poetry': '📦',
      'cargo': '📦',
      'composer': '📦',
      'gemfile': '📦',
      'pods': '📦',
      'podspec': '📦',
      'pubspec': '📦',
      'mix': '📦',
      'rebar': '📦',
      'project': '📦',
      'xcodeproj': '📦', 'xcworkspace': '📦',
      'sublime-project': '📦', 'sublime-workspace': '📦',

      'png': '🖼️', 'jpg': '🖼️', 'jpeg': '🖼️', 'gif': '🖼️', 'svg': '🖼️', 'ico': '🖼️', 'webp': '🖼️', 'bmp': '🖼️',

      'mp4': '🎥', 'avi': '🎥', 'mov': '🎥', 'wmv': '🎥', 'flv': '🎥', 'webm': '🎥',

      'mp3': '🎵', 'wav': '🎵', 'ogg': '🎵', 'flac': '🎵', 'aac': '🎵',

      'pdf': '📕',
      'doc': '📝', 'docx': '📝',
      'xls': '📊', 'xlsx': '📊',
      'ppt': '📽️', 'pptx': '📽️',

      'zip': '📦', 'rar': '📦', '7z': '📦', 'tar': '📦', 'gz': '📦', 'bz2': '📦',

      'exe': '⚙️', 'dll': '⚙️', 'so': '⚙️', 'dylib': '⚙️',
      'db': '🗄️', 'sqlite': '🗄️', 'sqlite3': '🗄️',
      'lock': '🔒',
      'license': '📜', 'licence': '📜',
      'readme': '📖',
      'changelog': '📋',
      'contributing': '📋',
      'authors': '📋',
      'credits': '📋',
      'copying': '📋',
      'todo': '📋',
      'note': '📋',
      'notice': '📋',
      'version': '📋',
    };


    const specialFiles: { [key: string]: string } = {
      'dockerfile': '🐳',
      'makefile': '⚙️',
      'readme': '📖',
      'license': '📜',
      'changelog': '📋',
      'contributing': '📋',
      'authors': '📋',
      'credits': '📋',
      'copying': '📋',
      'todo': '📋',
      'note': '📋',
      'notice': '📋',
      'version': '📋',
      '.gitignore': '📁',
      '.gitattributes': '📁',
      '.gitmodules': '📁',
      '.gitkeep': '📁',
    };

    const lowerFileName = fileName.toLowerCase();


    if (specialFiles[lowerFileName]) {
      return specialFiles[lowerFileName];
    }


    if (extension && iconMap[extension]) {
      return iconMap[extension];
    }


    return '📄';
  }
}

