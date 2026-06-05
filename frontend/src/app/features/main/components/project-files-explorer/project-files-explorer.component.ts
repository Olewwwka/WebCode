import { Component, Input, signal, computed, OnInit, OnDestroy, ViewChild, ElementRef, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Subject, takeUntil } from 'rxjs';
import { FileService } from '../../services/file.service';
import { FileTreeDto, FileMetadataDto } from '../../models/file.dto';
import { ProjectLanguage } from '../../models/project.dto';
import { TuiAlertService } from '@taiga-ui/core';
import { FileTreeNodeVscodeComponent } from '../file-tree-node-vscode/file-tree-node-vscode.component';
import { CodeEditorComponent } from '../code-editor/code-editor.component';
import { CollaborationSignalRService } from '../../services/collaboration-signalr.service';
import { CollaborationApiService } from '../../services/collaboration-api.service';
import { ParticipantDto, FileStateDto } from '../../models/collaboration.dto';
import { AuthService } from '../../../auth/services/auth.service';

@Component({
  selector: 'app-project-files-explorer',
  standalone: true,
  imports: [CommonModule, FormsModule, FileTreeNodeVscodeComponent, CodeEditorComponent],
  templateUrl: './project-files-explorer.component.html',
  styleUrl: './project-files-explorer.component.scss'
})
export class ProjectFilesExplorerComponent implements OnInit, OnDestroy {
  @Input() projectId!: string;
  @Input() projectLanguage!: ProjectLanguage;
  @Input() canUpload: boolean = false;
  @Input() canDelete: boolean = false;
  @Input() canCreate: boolean = false;

  @ViewChild('fileInput') fileInput!: ElementRef<HTMLInputElement>;

  fileTree = signal<FileTreeDto | null>(null);
  selectedFile = signal<FileMetadataDto | null>(null);
  isLoading = signal<boolean>(false);
  isDragOver = signal<boolean>(false);
  creatingFile = signal<boolean>(false);
  creatingFolder = signal<boolean>(false);
  renamingFile = signal<boolean>(false);
  movingFile = signal<boolean>(false);
  newFileName = signal<string>('');
  newFileParentPath = signal<string>('');
  renameNode = signal<FileTreeDto | null>(null);
  moveNode = signal<FileTreeDto | null>(null);
  searchQuery = signal<string>('');
  openTabs = signal<(FileMetadataDto & { hasChanges?: boolean })[]>([]);
  explorerWidth = signal<number>(300);
  collapseVersion = signal<number>(0);
  filteredFileTree = computed(() => this.filterTree(this.fileTree(), this.searchQuery().trim().toLowerCase()));


  contextMenuVisible = signal<boolean>(false);
  contextMenuPosition = signal<{ x: number; y: number }>({ x: 0, y: 0 });
  contextMenuNode = signal<FileTreeDto | null>(null);


  participants = signal<ParticipantDto[]>([]);
  presenceByFile = signal<Record<string, ParticipantDto[]>>({});
  private currentFileId: string | null = null;
  private participant: ParticipantDto | null = null;
  private isResizingExplorer = false;
  private resizeStartX = 0;
  private resizeStartWidth = 0;

  private destroy$ = new Subject<void>();

  private collabApi = inject(CollaborationApiService);

  constructor(
    private fileService: FileService,
    private alerts: TuiAlertService,
    private collaboration: CollaborationSignalRService,
    private authService: AuthService
  ) {

    document.addEventListener('click', (event) => {
      const target = event.target as HTMLElement;

      if (!target.closest('.context-menu')) {
        this.contextMenuVisible.set(false);
      }
    });


    document.addEventListener('contextmenu', (event) => {
      const target = event.target as HTMLElement;

      if (target.closest('.tree-container') || 
          target.closest('.tree-node') || 
          target.closest('.empty-state') ||
          target.closest('.file-tree-panel')) {
        event.preventDefault();
      }

      if (!target.closest('.tree-container') && 
          !target.closest('.tree-node') && 
          !target.closest('.empty-state') &&
          !target.closest('.file-tree-panel') &&
          !target.closest('.context-menu')) {
        this.contextMenuVisible.set(false);
      }
    });
  }

  private setupCollaboration(): void {
    const user = this.authService.currentUser();
    if (!user) {
      return;
    }

    this.participant = {
      userId: user.id,
      name: user.name,
      avatarUrl: user.photoPath || '',
      color: this.pickColor(user.id)
    };

    this.collaboration.connect(this.projectId, this.participant);

    this.collaboration.presenceChanged$
      .pipe(takeUntil(this.destroy$))
      .subscribe(payload => {
        if (payload.projectId === this.projectId) {
          this.participants.set(payload.participants);
        }
      });

    this.collaboration.filePresenceUpdated$
      .pipe(takeUntil(this.destroy$))
      .subscribe(payload => {
        this.updatePresenceMap(payload.fileId, payload.participants);
      });

    this.collaboration.fileState$
      .pipe(takeUntil(this.destroy$))
      .subscribe((state: FileStateDto) => {
        this.updatePresenceMap(state.fileId, state.participants);
      });
  }

  private updatePresenceMap(fileId: string, participants: ParticipantDto[]) {
    this.presenceByFile.update(prev => {
      const next: Record<string, ParticipantDto[]> = { ...prev };


      if (!participants.length) {
        console.debug('[collab] empty payload for file', fileId, 'prev', prev[fileId]);
        return next;
      }

      const incoming = Object.values(
        participants.reduce<Record<string, ParticipantDto>>((acc, p) => {
          acc[p.userId] = p;
          return acc;
        }, {})
      );
      const incomingIds = new Set(incoming.map(p => p.userId));

      console.debug('[collab] updatePresenceMap file', fileId, 'incoming', incoming, 'prev[file]', prev[fileId]);


      Object.entries(next).forEach(([fid, users]) => {
        if (fid === fileId) return;
        const filtered = users.filter(u => !incomingIds.has(u.userId));
        if (filtered.length) {
          next[fid] = filtered;
        } else {
          delete next[fid];
        }
      });


      const existingTarget = (next[fileId] ?? []).filter(u => !incomingIds.has(u.userId));
      const merged = Object.values(
        [...existingTarget, ...incoming].reduce<Record<string, ParticipantDto>>((acc, p) => {
          acc[p.userId] = p;
          return acc;
        }, {})
      );

      if (merged.length) {
        next[fileId] = merged;
      } else {
        delete next[fileId];
      }

      return next;
    });
  }

  private removeSelfFromFile(fileId: string): void {
    if (!this.participant) return;
    this.presenceByFile.update(prev => {
      const existing = prev[fileId];
      if (!existing) return prev;
      const filtered = existing.filter(p => p.userId !== this.participant!.userId);
      const next = { ...prev };
      if (filtered.length) {
        next[fileId] = filtered;
      } else {
        delete next[fileId];
      }
      return next;
    });
  }

  private loadPresenceSnapshot(): void {
    this.collabApi.getPresence(this.projectId)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (data) => {
          data.forEach(p => this.updatePresenceMap(p.fileId, p.participants as ParticipantDto[]));
        },
        error: (err) => {
          console.warn('Failed to load presence snapshot', err);
        }
      });
  }

  private pickColor(seed: string): string {
    const palette = ['#F87171', '#60A5FA', '#34D399', '#FBBF24', '#A78BFA', '#F472B6', '#38BDF8', '#FB7185', '#22D3EE', '#C084FC'];
    let hash = 0;
    for (let i = 0; i < seed.length; i++) {
      hash = seed.charCodeAt(i) + ((hash << 5) - hash);
    }
    const index = Math.abs(hash) % palette.length;
    return palette[index];
  }

  ngOnInit(): void {
    this.setupCollaboration();
    this.loadFileTree();
    this.loadPresenceSnapshot();
  }

  ngOnDestroy(): void {
    if (this.currentFileId) {
      this.collaboration.closeFile(this.projectId, this.currentFileId);
    }
    this.collaboration.leaveProject(this.projectId);
    this.collaboration.disconnect();
    this.destroy$.next();
    this.destroy$.complete();
  }

  loadFileTree(): void {
    this.isLoading.set(true);
    this.fileService.getFileTree(this.projectId)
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

  onFileSelected(file: FileMetadataDto): void {
    if (this.currentFileId && this.currentFileId !== file.id) {
      this.collaboration.closeFile(this.projectId, this.currentFileId);
      this.removeSelfFromFile(this.currentFileId);
    }
    this.selectedFile.set(file);
    this.openFileTab(file);
    this.currentFileId = file.id;
    if (this.participant) {
      this.collaboration.openFile(this.projectId, file.id, this.participant);
    }
  }

  selectOpenTab(file: FileMetadataDto): void {
    this.onFileSelected(file);
  }

  closeOpenTab(event: MouseEvent, fileId: string): void {
    event.stopPropagation();
    const tab = this.openTabs().find(item => item.id === fileId);

    if (tab?.hasChanges && !confirm(`Файл "${tab.fileName}" не сохранен. Закрыть вкладку?`)) {
      return;
    }

    const tabs = this.openTabs();
    const index = tabs.findIndex(item => item.id === fileId);
    const nextTabs = tabs.filter(item => item.id !== fileId);
    this.openTabs.set(nextTabs);

    if (this.selectedFile()?.id !== fileId) {
      return;
    }

    const nextActive = nextTabs[index] ?? nextTabs[index - 1] ?? null;

    if (nextActive) {
      this.onFileSelected(nextActive);
      return;
    }

    if (this.currentFileId) {
      this.collaboration.closeFile(this.projectId, this.currentFileId);
      this.removeSelfFromFile(this.currentFileId);
    }

    this.selectedFile.set(null);
    this.currentFileId = null;
  }

  onEditorDirtyStateChange(fileId: string, hasChanges: boolean): void {
    this.openTabs.update(tabs =>
      tabs.map(tab => (tab.id === fileId ? { ...tab, hasChanges } : tab))
    );
  }

  clearSearch(): void {
    this.searchQuery.set('');
  }

  collapseAll(): void {
    this.collapseVersion.update(value => value + 1);
  }

  startExplorerResize(event: MouseEvent): void {
    this.isResizingExplorer = true;
    this.resizeStartX = event.clientX;
    this.resizeStartWidth = this.explorerWidth();
    document.body.style.cursor = 'col-resize';
    document.body.style.userSelect = 'none';

    const onMouseMove = (moveEvent: MouseEvent) => {
      if (!this.isResizingExplorer) return;
      const nextWidth = Math.max(220, Math.min(520, this.resizeStartWidth + moveEvent.clientX - this.resizeStartX));
      this.explorerWidth.set(nextWidth);
    };

    const onMouseUp = () => {
      this.isResizingExplorer = false;
      document.body.style.cursor = '';
      document.body.style.userSelect = '';
      document.removeEventListener('mousemove', onMouseMove);
      document.removeEventListener('mouseup', onMouseUp);
    };

    document.addEventListener('mousemove', onMouseMove);
    document.addEventListener('mouseup', onMouseUp);
    event.preventDefault();
    event.stopPropagation();
  }

  onContextMenu(event: { node: FileTreeDto | null; x: number; y: number }): void {
    this.contextMenuNode.set(event.node);
    this.contextMenuPosition.set({ x: event.x, y: event.y });
    this.contextMenuVisible.set(true);
  }

  onContextMenuOnEmpty(event: MouseEvent): void {

    event.preventDefault();
    this.contextMenuNode.set(null);
    this.contextMenuPosition.set({ x: event.clientX, y: event.clientY });
    this.contextMenuVisible.set(true);
  }

  onContextCreateFile(): void {
    this.contextMenuVisible.set(false);
    this.startCreatingFile(this.contextMenuNode());
  }

  onContextCreateFolder(): void {
    this.contextMenuVisible.set(false);
    this.startCreatingFolder(this.contextMenuNode());
  }

  onContextUploadFile(): void {
    this.contextMenuVisible.set(false);
    this.fileInput.nativeElement.click();
  }

  onFileInputChange(event: Event): void {
    const input = event.target as HTMLInputElement;
    if (input.files && input.files.length > 0) {
      const parentPath = this.contextMenuNode()?.filePath || '';
      Array.from(input.files).forEach(file => {
        this.uploadFile(file, parentPath);
      });
      input.value = '';
    }
  }

  onContextRenameFile(): void {
    this.contextMenuVisible.set(false);
    const node = this.contextMenuNode();
    if (!node || node.children) return; 

    this.renameNode.set(node);
    this.newFileName.set(node.fileName);
    this.renamingFile.set(true);
  }

  onContextMoveFile(): void {
    this.contextMenuVisible.set(false);
    const node = this.contextMenuNode();
    if (!node) return;

    this.moveNode.set(node);
    this.newFileParentPath.set(node.filePath.split('/').slice(0, -1).join('/'));
    this.movingFile.set(true);
  }

  cancelRenaming(): void {
    this.renamingFile.set(false);
    this.renameNode.set(null);
    this.newFileName.set('');
  }

  cancelMoving(): void {
    this.movingFile.set(false);
    this.moveNode.set(null);
    this.newFileParentPath.set('');
  }

  renameFile(): void {
    const node = this.renameNode();
    const newName = this.newFileName().trim();
    if (!node || !newName || newName === node.fileName) {
      this.cancelRenaming();
      return;
    }


    this.fileService.getFileMetadata(this.projectId, node.id)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (fileMetadata) => {
          this.fileService.renameFile(this.projectId, fileMetadata.id, { newFileName: newName })
            .pipe(takeUntil(this.destroy$))
            .subscribe({
              next: () => {
                this.alerts.open('Файл успешно переименован', { label: 'Успех' }).subscribe();
                this.loadFileTree();
                this.cancelRenaming();

                if (this.selectedFile()?.id === fileMetadata.id) {
                  this.selectedFile.set({ ...fileMetadata, fileName: newName });
                }
              },
              error: (error) => {
                console.error('Error renaming file:', error);
                this.alerts.open(
                  error.error?.message || 'Ошибка при переименовании файла',
                  { label: 'Ошибка' }
                ).subscribe();
              }
            });
        },
        error: (error) => {
          console.error('Error getting file metadata for rename:', error);
          this.alerts.open('Ошибка при получении метаданных файла', { label: 'Ошибка' }).subscribe();
        }
      });
  }

  moveFile(): void {
    const node = this.moveNode();
    const newPath = this.newFileParentPath().trim();
    if (!node || !newPath) {
      this.cancelMoving();
      return;
    }


    this.fileService.getFileMetadata(this.projectId, node.id)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (fileMetadata) => {
          const newFullPath = newPath ? `${newPath}/${node.fileName}` : node.fileName;
          if (newFullPath === fileMetadata.filePath) {
            this.cancelMoving();
            return;
          }

          this.fileService.moveFile(this.projectId, fileMetadata.id, { newPath: newFullPath })
            .pipe(takeUntil(this.destroy$))
            .subscribe({
              next: () => {
                this.alerts.open('Файл успешно перемещен', { label: 'Успех' }).subscribe();
                this.loadFileTree();
                this.cancelMoving();

                if (this.selectedFile()?.id === fileMetadata.id) {
                  this.selectedFile.set({ ...fileMetadata, filePath: newFullPath });
                }
              },
              error: (error) => {
                console.error('Error moving file:', error);
                this.alerts.open(
                  error.error?.message || 'Ошибка при перемещении файла',
                  { label: 'Ошибка' }
                ).subscribe();
              }
            });
        },
        error: (error) => {
          console.error('Error getting file metadata for move:', error);
          this.alerts.open('Ошибка при получении метаданных файла', { label: 'Ошибка' }).subscribe();
        }
      });
  }

  onContextDeleteFile(): void {
    this.contextMenuVisible.set(false);
    const node = this.contextMenuNode();
    if (!node) return;

    if (!confirm(`Вы уверены, что хотите удалить "${node.fileName}"?`)) {
      return;
    }

    this.fileService.getProjectFiles(this.projectId, { path: node.filePath, size: 1 })
      .subscribe({
        next: (result) => {
          if (result.items.length > 0) {
            const file = result.items[0];
            this.fileService.deleteFile(this.projectId, file.id, false)
              .subscribe({
                next: () => {
                  this.alerts.open('Файл успешно удален', { label: 'Успех' }).subscribe();
                  this.loadFileTree();
                  if (this.selectedFile()?.id === file.id) {
                    this.selectedFile.set(null);
                  }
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

  onDragOver(event: DragEvent): void {
    event.preventDefault();
    event.stopPropagation();
    this.isDragOver.set(true);
  }

  onDragLeave(event: DragEvent): void {
    event.preventDefault();
    event.stopPropagation();
    this.isDragOver.set(false);
  }

  onDrop(event: DragEvent): void {
    event.preventDefault();
    event.stopPropagation();
    this.isDragOver.set(false);

    if (!this.canUpload) {
      this.alerts.open('У вас нет прав на загрузку файлов', { label: 'Ошибка' }).subscribe();
      return;
    }

    const files = event.dataTransfer?.files;
    if (!files || files.length === 0) {
      return;
    }


    Array.from(files).forEach(file => {
      this.uploadFile(file, '');
    });
  }

  uploadFile(file: File, parentPath: string = ''): void {

    let filePath: string;
    if (file.name === '.gitkeep') {

      filePath = parentPath ? `${parentPath}/.gitkeep` : '.gitkeep';
    } else {

      filePath = parentPath ? `${parentPath}/${file.name}` : file.name;
    }
    const fileType = this.getFileType(file.name);

    const request = {
      fileName: file.name,
      filePath: filePath,
      fileSize: file.size,
      fileType: fileType,
      contentType: file.type || 'application/octet-stream'
    };

    this.fileService.generateUploadUrl(this.projectId, request)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (presignedUrl) => {
          this.fileService.uploadFileToMinIO(presignedUrl.uploadUrl, file)
            .subscribe({
              next: () => {
                const completeRequest = {
                  minIOObjectName: `projects/${this.projectId}/files/${filePath}`,
                  fileSize: file.size,
                  fileType: fileType
                };

                this.fileService.completeFileUpload(
                  this.projectId,
                  presignedUrl.fileId,
                  completeRequest
                ).subscribe({
                  next: () => {
                    this.alerts.open(`Файл "${file.name}" успешно загружен`, { label: 'Успех' }).subscribe();
                    this.loadFileTree();
                  },
                  error: (error) => {
                    console.error('Error completing upload:', error);
                    this.alerts.open(
                      error.error?.message || 'Ошибка при завершении загрузки',
                      { label: 'Ошибка' }
                    ).subscribe();
                  }
                });
              },
              error: (error) => {
                console.error('Error uploading to MinIO:', error);
                this.alerts.open(
                  'Ошибка при загрузке файла на сервер',
                  { label: 'Ошибка' }
                ).subscribe();
              }
            });
        },
        error: (error) => {
          console.error('Error generating upload URL:', error);
          this.alerts.open(
            error.error?.message || 'Ошибка при получении URL для загрузки',
            { label: 'Ошибка' }
          ).subscribe();
        }
      });
  }

  startCreatingFile(node: FileTreeDto | null): void {
    if (!this.canCreate) {
      this.alerts.open('У вас нет прав на создание файлов', { label: 'Ошибка' }).subscribe();
      return;
    }


    const parentPath = node && (node.children && node.children.length > 0) 
      ? node.filePath 
      : (node ? node.filePath.split('/').slice(0, -1).join('/') : '');
    this.newFileParentPath.set(parentPath);
    this.newFileName.set('');
    this.creatingFile.set(true);
    this.creatingFolder.set(false);
  }

  startCreatingFolder(node: FileTreeDto | null): void {
    if (!this.canCreate) {
      this.alerts.open('У вас нет прав на создание папок', { label: 'Ошибка' }).subscribe();
      return;
    }


    const parentPath = node && (node.children && node.children.length > 0) 
      ? node.filePath 
      : (node ? node.filePath.split('/').slice(0, -1).join('/') : '');
    this.newFileParentPath.set(parentPath);
    this.newFileName.set('');
    this.creatingFolder.set(true);
    this.creatingFile.set(false);
  }

  cancelCreatingFile(): void {
    this.creatingFile.set(false);
    this.creatingFolder.set(false);
    this.newFileName.set('');
  }

  createFile(): void {
    const fileName = this.newFileName().trim();
    if (!fileName) {
      this.alerts.open(this.creatingFolder() ? 'Введите имя папки' : 'Введите имя файла', { label: 'Ошибка' }).subscribe();
      return;
    }

    if (this.creatingFolder()) {


      const folderPath = this.newFileParentPath() 
        ? `${this.newFileParentPath()}/${fileName}`
        : fileName;

      const emptyFile = new File([''], '.gitkeep', { type: 'text/plain' });
      this.uploadFile(emptyFile, folderPath);
    } else {

      const emptyFile = new File([''], fileName, { type: 'text/plain' });
      this.uploadFile(emptyFile, this.newFileParentPath());
    }

    this.cancelCreatingFile();
  }

  onFileDeleted(): void {
    this.loadFileTree();
  }

  private openFileTab(file: FileMetadataDto): void {
    this.openTabs.update(tabs => {
      if (tabs.some(tab => tab.id === file.id)) {
        return tabs;
      }

      return [...tabs, { ...file, hasChanges: false }];
    });
  }

  private filterTree(node: FileTreeDto | null, query: string): FileTreeDto | null {
    if (!node || !query) {
      return node;
    }

    const children = node.children
      ?.map(child => this.filterTree(child, query))
      .filter((child): child is FileTreeDto => Boolean(child));
    const matches = node.fileName.toLowerCase().includes(query) || node.filePath.toLowerCase().includes(query);

    if (matches || children?.length) {
      return {
        ...node,
        children
      };
    }

    return null;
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
}
