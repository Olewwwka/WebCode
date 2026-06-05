import { Component, Input, Output, EventEmitter, signal, effect, OnInit, OnDestroy, ViewChild, ElementRef, AfterViewInit, OnChanges, SimpleChanges } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ChatComponent } from '../chat/chat.component';
import { Subject, debounceTime, takeUntil, firstValueFrom } from 'rxjs';
import { FileService } from '../../services/file.service';
import { RunnerService } from '../../services/runner.service';
import { ExecutionSignalRService } from '../../services/execution-signalr.service';
import { MonacoEditorService } from '../../services/monaco-editor.service';
import { FileMetadataDto } from '../../models/file.dto';
import { ExecutionJobDto, ExecutionLanguage, JobStatus, CreateExecutionJobRequest } from '../../models/execution.dto';
import { ProjectLanguage } from '../../models/project.dto';
import { TuiAlertService } from '@taiga-ui/core';
import { ExecutionCompletedEvent } from '../../services/execution-signalr.service';
import { CollaborationSignalRService } from '../../services/collaboration-signalr.service';
import { CollaborationApiService, FileHistoryDto } from '../../services/collaboration-api.service';
import { ParticipantDto, CursorDto, LineLockDto, FileStateDto, ChangeRecordDto, FileLockDto } from '../../models/collaboration.dto';
import { AuthService } from '../../../auth/services/auth.service';
import { SubscriptionService } from '../../services/subscription.service';
import { ThemeService } from '../../../../core/services/theme.service';

interface LintDiagnostic {
  line: number;
  column: number;
  message: string;
  severity: 'error' | 'warning' | 'info';
}

@Component({
  selector: 'app-code-editor',
  standalone: true,
  imports: [CommonModule, FormsModule, ChatComponent],
  templateUrl: './code-editor.component.html',
  styleUrl: './code-editor.component.scss'
})
export class CodeEditorComponent implements OnInit, OnDestroy, AfterViewInit, OnChanges {
  @Input() file!: FileMetadataDto;
  @Input() projectId!: string;
  @Input() projectLanguage!: ProjectLanguage;
  @Input() canEdit: boolean = false;
  @Output() dirtyStateChange = new EventEmitter<boolean>();

  content = signal<string>('');
  originalContent = signal<string>('');
  isLoading = signal<boolean>(false);
  isSaving = signal<boolean>(false);
  hasChanges = signal<boolean>(false);
  cursorPosition = signal<{ line: number; column: number }>({ line: 1, column: 1 });




  showRunSettings = signal<boolean>(false);
  isRunning = signal<boolean>(false);
  currentJob = signal<ExecutionJobDto | null>(null);
  logs = signal<string[]>([]);
  systemLogs = signal<string[]>([]); 
  terminalOutput = signal<string[]>([]); 
  output = signal<string>('');
  error = signal<string>('');
  executionTime = signal<number>(0);



  entryPoint = signal<string>('');
  timeoutSeconds = signal<number>(30);
  resourceLimits = signal<{ cpu?: string; memory?: string }>({
    cpu: '500m',
    memory: '512Mi'
  });


  resourceTierIndex = signal<number>(0);
  private resourceTiers = [
    { name: 'Bronze', timeout: 30, cpu: '500m', memory: '512Mi' },
    { name: 'Silver', timeout: 60, cpu: '1', memory: '1Gi' },
    { name: 'Gold', timeout: 120, cpu: '2', memory: '2Gi' }
  ];


  isTerminalVisible = signal<boolean>(false);
  activeTerminalTab = signal<'terminal' | 'output' | 'problems'>('terminal');
  terminalHeight = signal<number>(300);
  isChatOpen = signal<boolean>(false);
  private isResizing = false;
  private resizeStartY = 0;
  private resizeStartHeight = 0;

  private contentSubject = new Subject<string>();
  private destroy$ = new Subject<void>();
  private pollInterval?: number;

  @ViewChild('editorContainer', { static: false }) editorContainer?: ElementRef<HTMLDivElement>;
  @ViewChild('terminalOutputContainer', { static: false }) terminalOutputContainer?: ElementRef<HTMLDivElement>;
  @ViewChild('outputContainer', { static: false }) outputContainer?: ElementRef<HTMLDivElement>;
  @ViewChild('problemsContainer', { static: false }) problemsContainer?: ElementRef<HTMLDivElement>;
  @ViewChild('diffEditorContainer', { static: false }) diffEditorContainer?: ElementRef<HTMLDivElement>;

  private monacoEditor: any = null;
  private diffEditor: any = null;
  private monacoEditorDisposable: any = null;
  private isInitializingMonaco = false;
  private currentFileId: string | null = null; 
  private currentModel: any = null; 
  private lintOwner = 'code-editor-lint';
  private diffDecorations: string[] = [];
  private remoteCursorDecorations: string[] = [];
  private remoteLockDecorations: string[] = [];
  private historyHighlightDecorations: string[] = [];
  private cursorSendTimer?: any;
  private collabParticipant: ParticipantDto | null = null;
  private collabReady = false;
  private remoteCursors: CursorDto[] = [];
  private remoteLocks: LineLockDto[] = [];
  private myLocks: LineLockDto[] = [];
  private participantMap: Record<string, ParticipantDto> = {};
  private currentEditLock: FileLockDto | null = null;
  isFileLocked = signal<boolean>(false);
  lockedByUser = signal<string>('');
  historyVisibleSig = signal<boolean>(false);
  historyItems = signal<(FileHistoryDto | ChangeRecordDto)[]>([]);
  isHistoryLoading = signal<boolean>(false);
  diffEditorVisible = signal<boolean>(false);
  diffOriginal = signal<string>('');
  diffModified = signal<string>('');
  diffTitle = signal<string>('');

  constructor(
    private fileService: FileService,
    private runnerService: RunnerService,
    private signalRService: ExecutionSignalRService,
    private monacoEditorService: MonacoEditorService,
    private alerts: TuiAlertService,
    private collaboration: CollaborationSignalRService,
    private collaborationApi: CollaborationApiService,
    private authService: AuthService,
    private subscriptionService: SubscriptionService,
    private themeService: ThemeService
  ) {
    effect(() => {
      const theme = this.themeService.currentTheme();

      if (this.monacoEditor || this.diffEditor) {
        this.monacoEditorService.setTheme(theme);
      }
    });
  }

  ngOnInit(): void {
    console.log('CodeEditorComponent ngOnInit - projectLanguage:', this.projectLanguage);


    if (this.file) {
      this.currentFileId = this.file.id;
    }

    this.loadFileContent();
    this.setupExecution();
    this.setDefaultEntryPoint();
    this.setupCollaboration();
  }

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['projectLanguage']) {
      console.log('CodeEditorComponent ngOnChanges - projectLanguage changed:', 
        changes['projectLanguage'].previousValue, '->', changes['projectLanguage'].currentValue);
    }

    if (changes['file'] && !changes['file'].firstChange) {
      const newFile = changes['file'].currentValue;
      const oldFile = changes['file'].previousValue;

      if (newFile && (!oldFile || newFile.id !== oldFile.id)) {
        console.log('File changed from', oldFile?.id || 'null', 'to', newFile.id);

        if (oldFile && this.hasChanges() && this.canEdit) {
          this.saveAndSwitchFile(oldFile.id, newFile);
          return;
        }

        this.switchToNewFile(newFile);
      }
    }
  }

  private async saveAndSwitchFile(oldFileId: string, newFile: FileMetadataDto): Promise<void> {
    try {
      const contentToSave = this.monacoEditor ? this.monacoEditor.getValue() : this.content();
      await this.saveFile(contentToSave);
      
      if (this.currentEditLock && this.collabParticipant?.userId === this.currentEditLock.userId) {
        await this.collaboration.releaseEditLock(this.projectId, oldFileId);
      }
    } catch (error) {
      console.error('Error saving file before switch:', error);
    }
    this.switchToNewFile(newFile);
  }

  private switchToNewFile(newFile: FileMetadataDto): void {
    this.currentFileId = newFile.id;
    this.content.set('');
    this.hasChanges.set(false);
    this.dirtyStateChange.emit(false);
    this.isFileLocked.set(false);
    this.lockedByUser.set('');
    this.currentEditLock = null;

    this.logs.set([]);
    this.systemLogs.set([]);
    this.terminalOutput.set([]);
    this.output.set('');
    this.error.set('');
    this.executionTime.set(0);

    if (this.monacoEditor) {
      if (this.currentModel) {
        try {
          this.currentModel.dispose();
        } catch (e) {
          console.warn('Error disposing model on file change:', e);
        }
        this.currentModel = null;
      }
      this.monacoEditor.setValue('');
    }

    this.loadFileContent();
    this.setDefaultEntryPoint();
    this.openCollaborationForFile(newFile.id);
  }

  async ngAfterViewInit(): Promise<void> {

    await new Promise(resolve => setTimeout(resolve, 0));



    await this.initMonacoEditor();

  }

  private async initMonacoEditor(): Promise<void> {

    if (this.monacoEditor) {
      return;
    }


    if (this.isInitializingMonaco) {
      return;
    }


    if (!this.editorContainer) {
      console.warn('editorContainer is not available yet, will retry...');

      setTimeout(() => {
        if (!this.monacoEditor && !this.isInitializingMonaco && this.editorContainer) {
          this.initMonacoEditor();
        }
      }, 100);
      return;
    }


    this.isInitializingMonaco = true;

    try {
      console.log('Initializing Monaco Editor...');
      const monaco = await this.monacoEditorService.getMonaco();
      const editor = monaco.editor;
      const language = this.monacoEditorService.getLanguageFromFileName(this.file?.fileName || '');

      console.log('Creating Monaco Editor with language:', language, 'content length:', this.content().length);

      this.monacoEditor = editor.create(this.editorContainer.nativeElement, {
        value: this.content() || '',
        language: language,
        theme: this.monacoEditorService.getThemeName(this.themeService.currentTheme()),
        automaticLayout: true,
        readOnly: !this.canEdit,
        minimap: { enabled: true },
        fontSize: 14,
        lineNumbers: 'on',
        roundedSelection: false,
        scrollBeyondLastLine: false,
        wordWrap: 'on',
        renderLineHighlight: 'all',
        renderLineHighlightOnlyWhenFocus: false,
        occurrencesHighlight: true,
        formatOnPaste: true,
        formatOnType: true,
        suggestOnTriggerCharacters: true,
        quickSuggestions: true,
        acceptSuggestionOnCommitCharacter: true,
        acceptSuggestionOnEnter: 'on',
        tabCompletion: 'on',
        wordBasedSuggestions: 'matchingDocuments',

        'editor.suggest.snippetsPreventQuickSuggestions': false,
        'editor.suggest.showKeywords': true,
        'editor.suggest.showSnippets': true,
        'editor.suggest.showClasses': true,
        'editor.suggest.showFunctions': true,
        'editor.suggest.showVariables': true,
        'editor.suggest.showProperties': true,
        'editor.suggest.showMethods': true,
      });

      console.log('Monaco Editor created successfully');
      this.updateCursorPosition();


      this.monacoEditorDisposable = this.monacoEditor.onDidChangeModelContent((e: any) => {
        const value = this.monacoEditor.getValue();
        this.onContentChange(value);
      });

      this.monacoEditor.onDidChangeCursorSelection(() => {
        this.updateCursorPosition();
        this.scheduleCursorBroadcast();
      });

      this.monacoEditor.onKeyDown((e: any) => {
        if ((e.ctrlKey || e.metaKey) && e.keyCode === 49) {
          e.preventDefault();
          if (this.canEdit && this.hasChanges()) {
            this.saveFile();
          }
          return;
        }
        
        if (this.isFileLocked()) {
          e.preventDefault();
          this.alerts.open(`Файл редактируется пользователем ${this.lockedByUser()}`, { label: 'Коллаборация' }).subscribe();
          return;
        }
        
        if (!this.currentEditLock && this.canEdit && this.file) {
          this.collaboration.acquireEditLock(this.projectId, this.file.id);
        }
      });




      setTimeout(() => {
        if (this.file) {
          this.updateMonacoEditor();

          this.currentFileId = this.file.id;
        }


        this.monacoEditor.layout();



        console.log('Monaco Editor initialized, waiting for content to load...');



        const content = this.content();
        if (content && !this.isLoading() && this.file && this.file.id === this.currentFileId) {

          setTimeout(() => {
            if (this.monacoEditor && this.file && this.file.id === this.currentFileId && !this.isLoading()) {
              const currentContent = this.monacoEditor.getValue();

              if (!currentContent || currentContent !== content) {
                console.log('Setting initial content in Monaco Editor, length:', content.length);
                this.monacoEditor.setValue(content);
                this.monacoEditor.layout();
                this.monacoEditor.setScrollPosition({ scrollTop: 0, scrollLeft: 0 });
              }
            }
          }, 300);
        }
      }, 200);


      this.isInitializingMonaco = false;
    } catch (error) {
      console.error('Error initializing Monaco Editor:', error);
      this.isInitializingMonaco = false;
      this.alerts.open('Ошибка инициализации редактора', { label: 'Ошибка' }).subscribe();
    }
  }

  private async updateMonacoEditor(): Promise<void> {
    if (!this.monacoEditor || !this.file) {
      return;
    }

    const language = this.monacoEditorService.getLanguageFromFileName(this.file.fileName);
    const model = this.monacoEditor.getModel();

    if (model) {
      const monaco = await this.monacoEditorService.getMonaco();
      monaco.editor.setModelLanguage(model, language);
    }
  }

  ngOnDestroy(): void {
    if (this.currentFileId) {
      if (this.currentEditLock && this.collabParticipant?.userId === this.currentEditLock.userId) {
        this.collaboration.releaseEditLock(this.projectId, this.currentFileId);
      }
      this.collaboration.closeFile(this.projectId, this.currentFileId);
    }

    if (this.currentModel) {
      try {
        this.currentModel.dispose();
      } catch (e) {
        console.warn('Error disposing model:', e);
      }
      this.currentModel = null;
    }


    if (this.monacoEditorDisposable) {
      this.monacoEditorDisposable.dispose();
    }
    if (this.monacoEditor) {
      this.monacoEditor.dispose();
    }

    this.destroy$.next();
    this.destroy$.complete();
    if (this.pollInterval) {
      clearInterval(this.pollInterval);
    }
    if (this.currentJob()) {
      this.signalRService.leaveExecutionGroup(this.currentJob()!.id);
    }
  }

  private setupExecution(): void {

    this.signalRService.connect();


    this.signalRService.logOutput$
      .pipe(takeUntil(this.destroy$))
      .subscribe(event => {
        if (event.jobId === this.currentJob()?.id) {
          const line = event.line.trim();


          if (!line) {
            return;
          }


          this.logs.update(logs => [...logs, line]);



          const isSystemLog = /^\[\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}\]/.test(line);

          if (isSystemLog) {

            this.systemLogs.update(logs => [...logs, line]);


            if (!this.isTerminalVisible()) {
              this.isTerminalVisible.set(true);
            }
            if (this.activeTerminalTab() !== 'problems') {
              this.activeTerminalTab.set('problems');
            }
          } else {


            const isBuildOutput = /^(Determining|Restored|MSBuild|Build succeeded|Build failed|Time Elapsed|ERROR:|WARNING:|Command completed|Executing:|Running|Building|Restoring|Found|Detected|App ->|Total)/i.test(line);

            if (isBuildOutput) {

              this.systemLogs.update(logs => [...logs, line]);

              if (!this.isTerminalVisible()) {
                this.isTerminalVisible.set(true);
              }
              if (this.activeTerminalTab() !== 'problems') {
                this.activeTerminalTab.set('problems');
              }
            } else {

              this.terminalOutput.update(output => [...output, line]);

              if (!this.isTerminalVisible()) {
                this.isTerminalVisible.set(true);
              }
              if (this.activeTerminalTab() !== 'terminal') {
                this.activeTerminalTab.set('terminal');
              }
            }
          }


          setTimeout(() => this.scrollToBottom(), 0);
        }
      });

    this.signalRService.executionCompleted$
      .pipe(takeUntil(this.destroy$))
      .subscribe(event => {
        if (event.jobId === this.currentJob()?.id) {
          this.onExecutionCompleted(event);
        }
      });
  }

  private setDefaultEntryPoint(): void {
    if (this.file) {
      this.entryPoint.set(this.file.fileName);
    }
  }

  loadFileContent(): void {
    if (!this.file || !this.file.id) {
      console.error('Cannot load file content: file is not available');
      this.isLoading.set(false);
      return;
    }


    this.currentFileId = this.file.id;

    console.log('Loading file content for file:', this.file.id, this.file.fileName);
    this.isLoading.set(true);
    this.fileService.getFileDownloadUrl(this.projectId, this.file.id)
      .subscribe({
        next: (downloadUrl) => {

          fetch(downloadUrl.downloadUrl)
            .then(response => {
              if (response.ok) {
                return response.text();
              }
              throw new Error('Failed to load file');
            })
            .then(text => {
              console.log('File content loaded, length:', text.length);
              this.content.set(text);
              this.originalContent.set(text);
              this.hasChanges.set(false);
              this.dirtyStateChange.emit(false);
              this.isLoading.set(false);
              void this.clearLintMarkers();


              const updateEditor = async () => {
                if (!this.monacoEditor) {
                  console.warn('Cannot update Monaco Editor: editor is null');
                  return;
                }


                if (this.file && this.file.id !== this.currentFileId) {
                  console.warn('File changed during load, skipping Monaco Editor update');
                  return;
                }

                console.log('Updating Monaco Editor with content, length:', text.length, 'for file:', this.file?.id);
                try {

                  if (this.editorContainer) {
                    const container = this.editorContainer.nativeElement;
                    const rect = container.getBoundingClientRect();
                    console.log('Editor container size:', rect.width, 'x', rect.height);

                    if (rect.width === 0 || rect.height === 0) {
                      console.warn('Editor container has zero size, will retry layout');
                      setTimeout(() => {
                        if (this.monacoEditor && this.file && this.file.id === this.currentFileId) {
                          this.monacoEditor.layout();
                          this.monacoEditor.setValue(text);
                          this.monacoEditor.focus();
                        }
                      }, 100);
                      return;
                    }
                  }


                  const monaco = await this.monacoEditorService.getMonaco();
                  const language = this.monacoEditorService.getLanguageFromFileName(this.file?.fileName || '');


                  if (this.currentModel) {
                    try {
                      this.currentModel.dispose();
                    } catch (e) {
                      console.warn('Error disposing old model:', e);
                    }
                    this.currentModel = null;
                  }


                  const uri = monaco.Uri.parse(`file:///${this.file?.id || 'unknown'}.${this.file?.fileName?.split('.').pop() || 'txt'}`);
                  const newModel = monaco.editor.createModel(text, language, uri);


                  this.currentModel = newModel;


                  this.monacoEditor.setModel(newModel);
                  this.updateCursorPosition();

                  console.log('Monaco Editor model updated with new content');


                  setTimeout(() => {
                    if (this.monacoEditor && this.file && this.file.id === this.currentFileId) {
                      this.monacoEditor.layout();

                      this.monacoEditor.setScrollPosition({ scrollTop: 0, scrollLeft: 0 });

                      this.monacoEditor.focus();


                      const currentValue = this.monacoEditor.getValue();
                      console.log('Monaco Editor updated successfully, current value length:', currentValue.length);

                      if (currentValue.length !== text.length || currentValue !== text) {
                        console.warn('Content mismatch detected, forcing update');

                        this.monacoEditor.setValue(text);
                        this.monacoEditor.layout();
                        this.monacoEditor.focus();
                      }


                      this.originalContent.set(text);
                      void this.updateDiffDecorations(text);
                      void this.applyLintMarkers(this.runBasicLint(text));
                    }
                  }, 50);
                } catch (error) {
                  console.error('Error updating Monaco Editor:', error);

                  try {
                    if (this.monacoEditor) {
                      this.monacoEditor.setValue(text);
                      this.updateMonacoEditor();
                      this.monacoEditor.layout();
                      this.monacoEditor.focus();
                    }
                  } catch (fallbackError) {
                    console.error('Fallback update failed:', fallbackError);
                  }
                }
              };


              if (!this.monacoEditor && this.editorContainer) {
                console.log('Monaco Editor not initialized, initializing...');
                setTimeout(async () => {
                  await this.initMonacoEditor();

                  setTimeout(() => updateEditor(), 100);
                }, 100);
              } else if (this.monacoEditor) {

                setTimeout(() => updateEditor(), 50);
              } else {

                console.warn('Monaco Editor not initialized yet, will retry after initialization');
                setTimeout(() => {
                  if (this.monacoEditor) {
                    updateEditor();
                  }
                }, 300);
              }
            })
            .catch(error => {
              console.error('Error loading file content:', error);
              this.alerts.open('Ошибка загрузки содержимого файла', { label: 'Ошибка' }).subscribe();
              this.isLoading.set(false);
            });
        },
        error: (error) => {
          console.error('Error getting download URL:', error);
          this.alerts.open('Ошибка получения ссылки для загрузки', { label: 'Ошибка' }).subscribe();
          this.isLoading.set(false);
        }
      });
  }

  onContentChange(value: string): void {
    this.content.set(value);
    this.hasChanges.set(true);
    this.dirtyStateChange.emit(true);

    void this.updateDiffDecorations(value);
    void this.applyLintMarkers(this.runBasicLint(value));
    if (this.canEdit) {
      this.contentSubject.next(value);
    }
  }

  async saveFile(content?: string): Promise<void> {
    if (this.isFileLocked()) {
      this.alerts.open(`Файл редактируется пользователем ${this.lockedByUser()}`, { label: 'Коллаборация' }).subscribe();
      return;
    }
    
    const contentToSave = content || (this.monacoEditor ? this.monacoEditor.getValue() : this.content());
    this.isSaving.set(true);

    try {
      const blob = new Blob([contentToSave], { type: this.file.fileType || 'text/plain' });
      const uploadFile = new File([blob], this.file.fileName, { type: this.file.fileType || 'text/plain' });
      const filePath = this.file.filePath;
      const request = {
        fileName: this.file.fileName,
        filePath: filePath,
        fileSize: uploadFile.size,
        fileType: this.file.fileType,
        contentType: this.file.fileType || 'text/plain',
        overwrite: true
      };

      const presignedUrl = await firstValueFrom(this.fileService.generateUploadUrl(this.projectId, request));
      await firstValueFrom(this.fileService.uploadFileToMinIO(presignedUrl.uploadUrl, uploadFile));

      const completeRequest = {
        minIOObjectName: `projects/${this.projectId}/files/${filePath}`,
        fileSize: uploadFile.size,
        fileType: this.file.fileType,
        overwrite: true
      };
      const meta = await firstValueFrom(this.fileService.completeFileUpload(
        this.projectId,
        presignedUrl.fileId,
        completeRequest
      ));

      await this.collaboration.saveFile(this.projectId, this.file.id, contentToSave, this.originalContent());

      this.hasChanges.set(false);
      this.dirtyStateChange.emit(false);
      this.originalContent.set(contentToSave);
      void this.updateDiffDecorations(contentToSave);
      void this.clearLintMarkers();
      this.file = { ...this.file, ...meta };
      this.alerts.open('Файл сохранен', { label: 'Успех' }).subscribe();
    } catch (error: any) {
      console.error('Error saving file:', error);
      this.alerts.open(error?.error?.message || 'Ошибка при сохранении файла', { label: 'Ошибка' }).subscribe();
    } finally {
      this.isSaving.set(false);
    }
  }

  getLanguage(): string {
    const extension = this.file.fileName.split('.').pop()?.toLowerCase();
    const languageMap: { [key: string]: string } = {
      'cs': 'csharp',
      'js': 'javascript',
      'ts': 'typescript',
      'html': 'html',
      'css': 'css',
      'json': 'json',
      'xml': 'xml',
      'md': 'markdown',
      'py': 'python',
      'java': 'java',
      'cpp': 'cpp',
      'c': 'c'
    };
    return languageMap[extension || ''] || 'plaintext';
  }


  toggleRunSettings(): void {
    this.showRunSettings.update(value => !value);
  }

  private mapProjectLanguageToExecutionLanguage(): ExecutionLanguage {

    let langValue: number;

    if (typeof this.projectLanguage === 'string') {

      const langKey = this.projectLanguage as keyof typeof ProjectLanguage;
      langValue = ProjectLanguage[langKey] as number;
    } else {

      langValue = this.projectLanguage as number;
    }

    const mapping: { [key: number]: ExecutionLanguage } = {
      [ProjectLanguage.CSharp]: ExecutionLanguage.CSharp,
      [ProjectLanguage.NodeJS]: ExecutionLanguage.NodeJs,
      [ProjectLanguage.Python]: ExecutionLanguage.Python,
      [ProjectLanguage.Java]: ExecutionLanguage.Java,
      [ProjectLanguage.Go]: ExecutionLanguage.Go,
      [ProjectLanguage.Rust]: ExecutionLanguage.Rust,
      [ProjectLanguage.CPlus]: ExecutionLanguage.CPlusPlus
    };

    const mapped = mapping[langValue];
    if (!mapped) {
      console.error('Unknown ProjectLanguage:', this.projectLanguage, 'Normalized to:', langValue, 'Available:', Object.keys(mapping));
      return ExecutionLanguage.NodeJs; 
    }
    return mapped;
  }

  async runProject(): Promise<void> {
    if (this.isRunning()) {
      return;
    }


    if (this.hasChanges() && this.canEdit) {
      try {
        await this.saveFileAsync(this.content());
      } catch (error: any) {
        console.error('Error saving file before execution:', error);
        this.alerts.open('Ошибка сохранения файла перед запуском: ' + (error.error?.message || error.message), { 
          label: 'Ошибка' 
        }).subscribe();
        this.isRunning.set(false);
        return;
      }
    }


    if (!this.isTerminalVisible()) {
      this.isTerminalVisible.set(true);
    }
    this.activeTerminalTab.set('terminal');

    this.isRunning.set(true);
    this.logs.set([]);
    this.systemLogs.set([]);
    this.terminalOutput.set([]);
    this.output.set('');
    this.error.set('');
    this.executionTime.set(0);


    const executionLanguage = this.mapProjectLanguageToExecutionLanguage();
    console.log('Project Language:', this.projectLanguage);
    console.log('Mapped Execution Language:', executionLanguage);

    const request: CreateExecutionJobRequest = {
      language: executionLanguage,
      useProjectFiles: true, 
      entryPoint: this.entryPoint() || undefined,
      timeoutSeconds: this.timeoutSeconds(),
      resourceLimits: {
        cpu: this.resourceLimits().cpu,
        memory: this.resourceLimits().memory,
        timeoutSeconds: this.timeoutSeconds()
      }
    };

    console.log('Execution Job Request:', request);

    try {
      const job = await this.runnerService.createExecutionJob(this.projectId, request).toPromise();
      if (job) {
        this.currentJob.set(job);
        await this.signalRService.joinExecutionGroup(job.id);
        this.startPolling(job.id);
      }
    } catch (error: any) {
      console.error('Error creating execution job:', error);
      this.alerts.open('Ошибка запуска проекта: ' + (error.error?.message || error.message), { 
        label: 'Ошибка' 
      }).subscribe();
      this.isRunning.set(false);
    }
  }

  private saveFileAsync(content: string): Promise<void> {
    return new Promise((resolve, reject) => {
      this.isSaving.set(true);


      const blob = new Blob([content], { type: 'text/plain' });
      const file = new File([blob], this.file.fileName, { type: this.file.fileType || 'text/plain' });


      this.fileService.deleteFile(this.projectId, this.file.id, false)
        .subscribe({
          next: () => {

            const filePath = this.file.filePath;
            const request = {
              fileName: this.file.fileName,
              filePath: filePath,
              fileSize: file.size,
              fileType: this.file.fileType,
              contentType: this.file.fileType || 'text/plain'
            };

            this.fileService.generateUploadUrl(this.projectId, request)
              .subscribe({
                next: (presignedUrl) => {
                  this.fileService.uploadFileToMinIO(presignedUrl.uploadUrl, file)
                    .subscribe({
                      next: () => {
                        const completeRequest = {
                          minIOObjectName: `projects/${this.projectId}/files/${filePath}`,
                          fileSize: file.size,
                          fileType: this.file.fileType
                        };

                        this.fileService.completeFileUpload(
                          this.projectId,
                          presignedUrl.fileId,
                          completeRequest
                        ).subscribe({
                          next: () => {
                            this.hasChanges.set(false);
                            this.dirtyStateChange.emit(false);
                            this.isSaving.set(false);
                            resolve();
                          },
                          error: (error) => {
                            console.error('Error completing upload:', error);
                            this.isSaving.set(false);
                            reject(error);
                          }
                        });
                      },
                      error: (error) => {
                        console.error('Error uploading file:', error);
                        this.isSaving.set(false);
                        reject(error);
                      }
                    });
                },
                error: (error) => {
                  console.error('Error generating upload URL:', error);
                  this.isSaving.set(false);
                  reject(error);
                }
              });
          },
          error: (error) => {
            console.error('Error deleting old file:', error);
            this.isSaving.set(false);
            reject(error);
          }
        });
    });
  }

  stopExecution(): void {
    if (this.currentJob()) {
      this.signalRService.leaveExecutionGroup(this.currentJob()!.id);
    }
    if (this.pollInterval) {
      clearInterval(this.pollInterval);
    }
    this.isRunning.set(false);
  }

  private startPolling(jobId: string): void {

    this.pollInterval = window.setInterval(() => {
      this.runnerService.getExecutionJob(this.projectId, jobId)
        .pipe(takeUntil(this.destroy$))
        .subscribe({
          next: (job) => {
            this.currentJob.set(job);
            if (job.status === JobStatus.Completed || 
                job.status === JobStatus.Failed || 
                job.status === JobStatus.Timeout) {
              this.onExecutionCompleted({
                jobId: job.id,
                status: job.status,
                output: job.output,
                error: job.error,
                executionTime: this.parseExecutionTime(job.executionTime)
              });
            }
          },
          error: (error) => {
            console.error('Error polling job status:', error);
          }
        });
    }, 3000); 
  }

  private onExecutionCompleted(event: ExecutionCompletedEvent): void {
    this.isRunning.set(false);
    if (this.pollInterval) {
      clearInterval(this.pollInterval);
    }

    if (event.output) {
      this.output.set(event.output);

      if (!this.isTerminalVisible()) {
        this.isTerminalVisible.set(true);
      }
      this.activeTerminalTab.set('output');
    }
    if (event.error) {
      this.error.set(event.error);

      if (!this.isTerminalVisible()) {
        this.isTerminalVisible.set(true);
      }
      this.activeTerminalTab.set('output');
    }
    if (event.executionTime) {
      this.executionTime.set(event.executionTime);
    }


    setTimeout(() => this.scrollToBottom(), 0);

    if (event.status === 'Completed') {
      this.alerts.open('Выполнение завершено успешно', { label: 'Успех' }).subscribe();
    } else {
      this.alerts.open('Выполнение завершено с ошибкой', { label: 'Ошибка' }).subscribe();
    }
  }

  private parseExecutionTime(timeSpan: string): number {
    const parts = timeSpan.split(':');
    if (parts.length === 3) {
      const hours = parseInt(parts[0], 10);
      const minutes = parseInt(parts[1], 10);
      const secondsParts = parts[2].split('.');
      const seconds = parseInt(secondsParts[0], 10);
      return hours * 3600 + minutes * 60 + seconds;
    }
    return 0;
  }

  clearExecutionOutput(): void {
    this.logs.set([]);
    this.output.set('');
    this.error.set('');
  }

  updateCpuLimit(value: string): void {
    this.resourceLimits.update(limits => ({
      ...limits,
      cpu: value
    }));
  }

  updateMemoryLimit(value: string): void {
    this.resourceLimits.update(limits => ({
      ...limits,
      memory: value
    }));
  }


  setResourceTier(index: number, event?: Event): void {

    if (index >= 1 && !this.hasTierAccess(index)) {

      if (event) {
        event.preventDefault();
        (event.target as HTMLInputElement).value = String(this.resourceTierIndex());
      }
      this.showSubscriptionRequiredDialog(index);
      return;
    }

    this.resourceTierIndex.set(index);
    const tier = this.resourceTiers[index];
    this.timeoutSeconds.set(tier.timeout);
    this.resourceLimits.set({ cpu: tier.cpu, memory: tier.memory });
  }

  showSubscriptionRequired = signal(false);
  requiredTierName = signal('');

  private showSubscriptionRequiredDialog(tierIndex: number): void {
    this.requiredTierName.set(this.resourceTiers[tierIndex].name);
    this.showSubscriptionRequired.set(true);
  }

  closeSubscriptionDialog(): void {
    this.showSubscriptionRequired.set(false);
  }

  goToSubscription(): void {
    this.showSubscriptionRequired.set(false);
    window.location.href = '/profile';
  }

  getCurrentTierName(): string {
    return this.resourceTiers[this.resourceTierIndex()].name;
  }

  getCurrentTierSpecs(): { timeout: number; cpu: string; memory: string } {
    const tier = this.resourceTiers[this.resourceTierIndex()];
    return { timeout: tier.timeout, cpu: tier.cpu, memory: tier.memory };
  }

  hasTierAccess(tierIndex: number): boolean {
    const userTierLevel = this.subscriptionService.currentTierLevel();
    return tierIndex <= userTierLevel;
  }

  hasGoldAccess(): boolean {
    return this.hasTierAccess(2);
  }

  hasSilverAccess(): boolean {
    return this.hasTierAccess(1);
  }


  private setupCollaboration(): void {
    const user = this.authService.currentUser();
    if (!user) {
      return;
    }
    this.collabParticipant = {
      userId: user.id,
      name: user.name,
      avatarUrl: user.photoPath || '',
      color: this.pickColor(user.id)
    };

    this.collaboration.connect(this.projectId, this.collabParticipant);
    this.collabReady = true;
    this.openCollaborationForFile(this.file?.id || null);

    this.collaboration.fileState$
      .pipe(takeUntil(this.destroy$))
      .subscribe(async (state: FileStateDto) => {
        if (!this.file || state.fileId !== this.file.id) return;
        this.remoteCursors = state.cursors;
        this.remoteLocks = state.locks;
        this.updateParticipantMap(state.participants);
        this.historyItems.set(state.history ?? []);
        
        this.currentEditLock = state.editLock ?? null;
        this.updateLockState();
        
        await this.renderRemoteCursors();
        await this.renderRemoteLocks();
      });

    this.collaboration.filePresenceUpdated$
      .pipe(takeUntil(this.destroy$))
      .subscribe(payload => {
        if (!this.file || payload.fileId !== this.file.id) return;
        this.updateParticipantMap(payload.participants);
      });

    this.collaboration.cursorUpdated$
      .pipe(takeUntil(this.destroy$))
      .subscribe(async cursor => {
        if (!this.file || cursor.fileId !== this.file.id) return;
        this.remoteCursors = [
          ...this.remoteCursors.filter(c => c.userId !== cursor.userId),
          cursor
        ];
        await this.renderRemoteCursors();
      });

    this.collaboration.linesLocked$
      .pipe(takeUntil(this.destroy$))
      .subscribe(async lock => {
        if (!this.file || lock.fileId !== this.file.id) return;
        this.remoteLocks = [
          ...this.remoteLocks.filter(l => !(l.userId === lock.userId && l.startLine === lock.startLine && l.endLine === lock.endLine)),
          lock
        ];
        if (this.collabParticipant && lock.userId === this.collabParticipant.userId) {
          this.myLocks = [
            ...this.myLocks.filter(l => !(l.startLine === lock.startLine && l.endLine === lock.endLine)),
            lock
          ];
        }
        await this.renderRemoteLocks();
      });

    this.collaboration.linesUnlocked$
      .pipe(takeUntil(this.destroy$))
      .subscribe(async data => {
        if (!this.file || data.fileId !== this.file.id) return;
        this.remoteLocks = this.remoteLocks.filter(l => !(l.startLine === data.startLine && l.endLine === data.endLine && l.userId === data.userId));
        this.myLocks = this.myLocks.filter(l => !(l.startLine === data.startLine && l.endLine === data.endLine && l.userId === data.userId));
        await this.renderRemoteLocks();
      });

    this.collaboration.changeApplied$
      .pipe(takeUntil(this.destroy$))
      .subscribe(change => {
        if (!this.file || change.fileId !== this.file.id) return;
        this.historyItems.update(list => [change, ...list].slice(0, 200));
      });

    this.collaboration.lockRejected$
      .pipe(takeUntil(this.destroy$))
      .subscribe(lock => {
        if (!this.file || lock.fileId !== this.file?.id) return;
        this.alerts.open('Строка занята другим участником', { label: 'Коллаборация' }).subscribe();
      });

    this.collaboration.fileLockAcquired$
      .pipe(takeUntil(this.destroy$))
      .subscribe(data => {
        if (!this.file || data.fileId !== this.file.id) return;
        this.currentEditLock = { fileId: data.fileId, userId: data.userId, userName: data.userName, lockedAt: data.lockedAt };
        this.updateLockState();
      });

    this.collaboration.fileLockReleased$
      .pipe(takeUntil(this.destroy$))
      .subscribe(data => {
        if (!this.file || data.fileId !== this.file.id) return;
        if (this.currentEditLock?.userId === data.userId) {
          this.currentEditLock = null;
          this.updateLockState();
        }
      });

    this.collaboration.fileLockRejected$
      .pipe(takeUntil(this.destroy$))
      .subscribe(data => {
        if (!this.file || data.fileId !== this.file.id) return;
        this.alerts.open(`Файл редактируется пользователем ${data.lockedBy.userName}`, { label: 'Коллаборация' }).subscribe();
      });

    this.collaboration.editBlocked$
      .pipe(takeUntil(this.destroy$))
      .subscribe(data => {
        if (!this.file || data.fileId !== this.file.id) return;
        this.alerts.open('Файл заблокирован другим пользователем', { label: 'Коллаборация' }).subscribe();
      });
  }

  private updateLockState(): void {
    if (!this.collabParticipant) return;
    
    if (this.currentEditLock && this.currentEditLock.userId !== this.collabParticipant.userId) {
      this.isFileLocked.set(true);
      this.lockedByUser.set(this.currentEditLock.userName);
      if (this.monacoEditor) {
        this.monacoEditor.updateOptions({ readOnly: true });
      }
    } else {
      this.isFileLocked.set(false);
      this.lockedByUser.set('');
      if (this.monacoEditor && this.canEdit) {
        this.monacoEditor.updateOptions({ readOnly: false });
      }
    }
  }

  private openCollaborationForFile(fileId: string | null): void {
    if (!this.collabReady || !fileId || !this.collabParticipant) {
      return;
    }
    this.currentFileId = fileId;
    this.collaboration.openFile(this.projectId, fileId, this.collabParticipant);
  }

  private updateCursorPosition(): void {
    if (!this.monacoEditor) {
      return;
    }

    const position = this.monacoEditor.getPosition?.();

    if (position) {
      this.cursorPosition.set({
        line: position.lineNumber,
        column: position.column,
      });
    }
  }

  private scheduleCursorBroadcast(): void {
    if (!this.monacoEditor || !this.file || !this.collabParticipant) {
      return;
    }
    if (this.cursorSendTimer) {
      clearTimeout(this.cursorSendTimer);
    }
    this.cursorSendTimer = setTimeout(() => {
      const selection = this.monacoEditor.getSelection();
      if (!selection) return;
      const cursor: CursorDto = {
        userId: this.collabParticipant!.userId,
        fileId: this.file!.id,
        line: selection.positionLineNumber,
        column: selection.positionColumn,
        endLine: selection.getEndPosition().lineNumber,
        endColumn: selection.getEndPosition().column
      };
      this.collaboration.sendCursor(this.projectId, this.file!.id, cursor);
    }, 120);
  }



  private async renderRemoteCursors(): Promise<void> {
    if (!this.monacoEditor || !this.file || !this.collabParticipant) return;
    const monaco = await this.monacoEditorService.getMonaco();
    const decorations = this.remoteCursors
      .filter(c => c.userId !== this.collabParticipant!.userId)
      .map(cursor => ({
        range: new monaco.Range(cursor.line, cursor.column, cursor.endLine || cursor.line, cursor.endColumn || cursor.column + 1),
        options: {
          className: 'remote-cursor-selection',
          isWholeLine: false,
          hoverMessage: [{ value: this.participantMap[cursor.userId]?.name || 'Участник' }]
        }
      }));
    this.remoteCursorDecorations = this.monacoEditor.deltaDecorations(this.remoteCursorDecorations, decorations);
  }

  private async renderRemoteLocks(): Promise<void> {
    if (!this.monacoEditor || !this.file || !this.collabParticipant) return;
    const monaco = await this.monacoEditorService.getMonaco();
    const decorations = this.remoteLocks
      .filter(l => l.fileId === this.file!.id && l.userId !== this.collabParticipant!.userId)
      .map(lock => ({
        range: new monaco.Range(lock.startLine, 1, lock.endLine, 1),
        options: {
          isWholeLine: true,
          className: 'remote-lock-range',
          linesDecorationsClassName: 'remote-lock-margin'
        }
      }));
    this.remoteLockDecorations = this.monacoEditor.deltaDecorations(this.remoteLockDecorations, decorations);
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


  toggleHistoryPanel(): void {
    this.historyVisibleSig.update(v => !v);
    if (this.historyVisibleSig()) {
      this.loadHistory();
    } else {
      this.clearHistoryHighlights();
    }
  }

  private loadHistory(): void {
    if (!this.file) return;
    this.isHistoryLoading.set(true);
    this.collaborationApi.getHistory(this.projectId, this.file.id)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (history) => {
          this.historyItems.set(history);
          this.isHistoryLoading.set(false);
        },
        error: () => {
          this.isHistoryLoading.set(false);
          this.alerts.open('Не удалось загрузить историю', { label: 'Коллаборация' }).subscribe();
        }
      });
  }

  async highlightChange(change: FileHistoryDto | ChangeRecordDto): Promise<void> {

    const historyChange = change as FileHistoryDto;
    if (historyChange.previousContent) {
      this.diffOriginal.set(historyChange.previousContent);
      this.diffModified.set(historyChange.patch);
      this.diffTitle.set(`Изменение от ${historyChange.userName || historyChange.userId} (${this.formatTimestamp(historyChange.timestamp)})`);
      this.diffEditorVisible.set(true);

      setTimeout(() => this.createDiffEditor(), 0);
    } else {

      if (!this.monacoEditor) return;
      this.clearHistoryHighlights();
      this.monacoEditor.revealLineInCenter(change.startLine);
      const monaco = await this.monacoEditorService.getMonaco();
      this.historyHighlightDecorations = this.monacoEditor.deltaDecorations(this.historyHighlightDecorations, [{
        range: new monaco.Range(change.startLine, 1, change.endLine, 1),
        options: {
          isWholeLine: true,
          className: 'history-highlight',
          linesDecorationsClassName: 'history-highlight-margin'
        }
      }]);
    }
  }

  private async createDiffEditor(): Promise<void> {
    if (!this.diffEditorContainer?.nativeElement) return;
    const monaco = await this.monacoEditorService.getMonaco();


    if (this.diffEditor) {
      this.diffEditor.dispose();
    }

    const language = this.getLanguageForMonaco(this.file?.fileName || '');
    const originalModel = monaco.editor.createModel(this.diffOriginal(), language);
    const modifiedModel = monaco.editor.createModel(this.diffModified(), language);

    this.diffEditor = monaco.editor.createDiffEditor(this.diffEditorContainer.nativeElement, {
      theme: this.monacoEditorService.getThemeName(this.themeService.currentTheme()),
      readOnly: true,
      renderSideBySide: true,
      automaticLayout: true
    });

    this.diffEditor.setModel({
      original: originalModel,
      modified: modifiedModel
    });
  }

  private getLanguageForMonaco(fileName: string): string {
    const ext = fileName.split('.').pop()?.toLowerCase() || '';
    const langMap: Record<string, string> = {
      'ts': 'typescript', 'tsx': 'typescript',
      'js': 'javascript', 'jsx': 'javascript',
      'cs': 'csharp', 'py': 'python',
      'go': 'go', 'rs': 'rust',
      'cpp': 'cpp', 'c': 'c', 'h': 'c',
      'java': 'java', 'json': 'json',
      'html': 'html', 'css': 'css', 'scss': 'scss',
      'md': 'markdown', 'xml': 'xml', 'yaml': 'yaml', 'yml': 'yaml'
    };
    return langMap[ext] || 'plaintext';
  }

  closeDiffEditor(): void {
    if (this.diffEditor) {
      this.diffEditor.dispose();
      this.diffEditor = null;
    }
    this.diffEditorVisible.set(false);
  }

  clearHistoryHighlights(): void {
    if (this.monacoEditor) {
      this.historyHighlightDecorations = this.monacoEditor.deltaDecorations(this.historyHighlightDecorations, []);
    }
  }


  formatTimestamp(ts: string): string {
    const date = new Date(ts);
    return date.toLocaleString();
  }

  private updateParticipantMap(participants: ParticipantDto[]): void {
    participants.forEach(p => {
      this.participantMap[p.userId] = p;
    });
  }

  private runBasicLint(content: string): LintDiagnostic[] {
    const diagnostics: LintDiagnostic[] = [];
    const lines = content.split(/\r?\n/);

    lines.forEach((line, index) => {
      const lineNumber = index + 1;

      if (line.length > 200) {
        diagnostics.push({
          line: lineNumber,
          column: 200,
          message: 'Строка длиннее 200 символов',
          severity: 'warning'
        });
      }

      if (/\s+$/.test(line)) {
        diagnostics.push({
          line: lineNumber,
          column: line.length || 1,
          message: 'Трейлинг-пробелы',
          severity: 'info'
        });
      }
    });

    return diagnostics;
  }

  private async applyLintMarkers(diagnostics: LintDiagnostic[]): Promise<void> {
    if (!this.currentModel) {
      return;
    }
    const monaco = await this.monacoEditorService.getMonaco();

    const markers = diagnostics.map(d => ({
      severity: d.severity === 'error'
        ? monaco.MarkerSeverity.Error
        : d.severity === 'warning'
          ? monaco.MarkerSeverity.Warning
          : monaco.MarkerSeverity.Info,
      message: d.message,
      startLineNumber: d.line,
      startColumn: Math.max(1, d.column),
      endLineNumber: d.line,
      endColumn: Math.max(1, d.column + 1)
    }));

    monaco.editor.setModelMarkers(this.currentModel, this.lintOwner, markers);
  }

  private async clearLintMarkers(): Promise<void> {
    if (!this.currentModel) {
      return;
    }
    const monaco = await this.monacoEditorService.getMonaco();
    monaco.editor.setModelMarkers(this.currentModel, this.lintOwner, []);
  }

  private async updateDiffDecorations(content: string): Promise<void> {
    if (!this.monacoEditor) {
      return;
    }
    const monaco = await this.monacoEditorService.getMonaco();
    const original = this.originalContent();
    const originalLines = original.split(/\r?\n/);
    const currentLines = content.split(/\r?\n/);
    const max = Math.max(originalLines.length, currentLines.length);
    const changed: number[] = [];

    for (let i = 0; i < max; i++) {
      if (originalLines[i] !== currentLines[i]) {
        changed.push(i + 1);
      }
    }

    const decorations = changed.map(line => ({
      range: new monaco.Range(line, 1, line, 1),
      options: {
        isWholeLine: true,
        linesDecorationsClassName: 'diff-decoration-margin'
      }
    }));

    this.diffDecorations = this.monacoEditor.deltaDecorations(this.diffDecorations, decorations);
  }


  toggleTerminal(): void {
    this.isTerminalVisible.update(visible => {
      const newVisible = !visible;

      setTimeout(() => {
        if (this.monacoEditor) {
          this.monacoEditor.layout();
        }
      }, 0);
      return newVisible;
    });
  }

  setActiveTerminalTab(tab: 'terminal' | 'output' | 'problems'): void {
    this.activeTerminalTab.set(tab);
    this.isTerminalVisible.set(true);
    setTimeout(() => this.scrollToBottom(), 0);
  }

  toggleChat(): void {
    this.isChatOpen.update(value => !value);
  }

  clearTerminal(): void {
    if (this.activeTerminalTab() === 'terminal') {
      this.terminalOutput.set([]);
    } else if (this.activeTerminalTab() === 'output') {
      this.output.set('');
      this.error.set('');
      this.executionTime.set(0);
    } else if (this.activeTerminalTab() === 'problems') {
      this.systemLogs.set([]);
    }
  }

  isErrorLog(log: string): boolean {
    return /ERROR|Error|error|FAILED|Failed|failed|Exception|exception/i.test(log);
  }

  isWarningLog(log: string): boolean {
    return /WARNING|Warning|warning|WARN|Warn|warn/i.test(log);
  }

  private scrollToBottom(): void {
    setTimeout(() => {
      let container: HTMLDivElement | undefined;

      if (this.activeTerminalTab() === 'terminal' && this.terminalOutputContainer) {
        container = this.terminalOutputContainer.nativeElement;
      } else if (this.activeTerminalTab() === 'output' && this.outputContainer) {
        container = this.outputContainer.nativeElement;
      } else if (this.activeTerminalTab() === 'problems' && this.problemsContainer) {
        container = this.problemsContainer.nativeElement;
      }

      if (container) {
        container.scrollTop = container.scrollHeight;
      }
    }, 10);
  }

  startResize(event: MouseEvent): void {
    if (!this.isTerminalVisible()) {
      return;
    }

    this.isResizing = true;
    this.resizeStartY = event.clientY;
    this.resizeStartHeight = this.terminalHeight();


    document.body.style.cursor = 'ns-resize';
    document.body.style.userSelect = 'none';

    const onMouseMove = (e: MouseEvent) => {
      if (!this.isResizing) return;




      const deltaY = this.resizeStartY - e.clientY;
      const newHeight = Math.max(100, Math.min(600, this.resizeStartHeight + deltaY));
      this.terminalHeight.set(newHeight);


      if (this.monacoEditor) {
        this.monacoEditor.layout();
      }
    };

    const onMouseUp = () => {
      this.isResizing = false;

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

}

