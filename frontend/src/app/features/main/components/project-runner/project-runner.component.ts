import { Component, Input, signal, OnInit, OnDestroy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Subject, takeUntil } from 'rxjs';
import { RunnerService } from '../../services/runner.service';
import { ExecutionSignalRService } from '../../services/execution-signalr.service';
import { ExecutionJobDto, ExecutionLanguage, JobStatus, CreateExecutionJobRequest } from '../../models/execution.dto';
import { ProjectLanguage } from '../../models/project.dto';
import { TuiAlertService } from '@taiga-ui/core';
import { ExecutionCompletedEvent } from '../../services/execution-signalr.service';

@Component({
  selector: 'app-project-runner',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './project-runner.component.html',
  styleUrl: './project-runner.component.scss'
})
export class ProjectRunnerComponent implements OnInit, OnDestroy {
  @Input() projectId!: string;
  @Input() projectLanguage!: ProjectLanguage;

  isRunning = signal<boolean>(false);
  currentJob = signal<ExecutionJobDto | null>(null);
  logs = signal<string[]>([]);
  output = signal<string>('');
  error = signal<string>('');
  executionTime = signal<number>(0);
  
  entryPoint = signal<string>(''); 
  timeoutSeconds = signal<number>(30);
  resourceLimits = signal<{ cpu?: string; memory?: string }>({
    cpu: '500m',
    memory: '512Mi'
  });

  private destroy$ = new Subject<void>();
  private pollInterval?: number;

  constructor(
    private runnerService: RunnerService,
    private signalRService: ExecutionSignalRService,
    private alerts: TuiAlertService
  ) {}

  ngOnInit(): void {
    this.signalRService.connect();

    this.signalRService.logOutput$
      .pipe(takeUntil(this.destroy$))
      .subscribe(event => {
        if (event.jobId === this.currentJob()?.id) {
          this.logs.update(logs => [...logs, event.line]);
        }
      });

    this.signalRService.executionCompleted$
      .pipe(takeUntil(this.destroy$))
      .subscribe(event => {
        if (event.jobId === this.currentJob()?.id) {
          this.onExecutionCompleted(event);
        }
      });

    this.setDefaultEntryPoint();
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
    if (this.pollInterval) {
      clearInterval(this.pollInterval);
    }
    if (this.currentJob()) {
      this.signalRService.leaveExecutionGroup(this.currentJob()!.id);
    }
  }

  private setDefaultEntryPoint(): void {
    const entryPoints: { [key: number]: string } = {
      [ProjectLanguage.NodeJS]: 'index.js',
      [ProjectLanguage.CSharp]: 'Program.cs',
      [ProjectLanguage.Python]: 'main.py',
      [ProjectLanguage.Java]: 'Main.java',
      [ProjectLanguage.Go]: 'main.go',
      [ProjectLanguage.Rust]: 'main.rs',
      [ProjectLanguage.CPlus]: 'main.cpp'
    };
    this.entryPoint.set(entryPoints[this.projectLanguage] || '');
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
      [ProjectLanguage.NodeJS]: ExecutionLanguage.NodeJs,
      [ProjectLanguage.CSharp]: ExecutionLanguage.CSharp,
      [ProjectLanguage.Python]: ExecutionLanguage.Python,
      [ProjectLanguage.Java]: ExecutionLanguage.Java,
      [ProjectLanguage.Go]: ExecutionLanguage.Go,
      [ProjectLanguage.Rust]: ExecutionLanguage.Rust,
      [ProjectLanguage.CPlus]: ExecutionLanguage.CPlusPlus
    };
    
    const mapped = mapping[langValue];
    if (!mapped) {
      console.error('Unknown ProjectLanguage:', this.projectLanguage, 'Normalized to:', langValue);
      return ExecutionLanguage.NodeJs; 
    }
    return mapped;
  }

  async runProject(): Promise<void> {
    if (this.isRunning()) {
      return;
    }

    this.isRunning.set(true);
    this.logs.set([]);
    this.output.set('');
    this.error.set('');
    this.executionTime.set(0);

    const request: CreateExecutionJobRequest = {
      language: this.mapProjectLanguageToExecutionLanguage(),
      useProjectFiles: true,
      entryPoint: this.entryPoint() || undefined,
      timeoutSeconds: this.timeoutSeconds(),
      resourceLimits: {
        cpu: this.resourceLimits().cpu,
        memory: this.resourceLimits().memory,
        timeoutSeconds: this.timeoutSeconds()
      }
    };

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
    }, 1000); 
  }

  private onExecutionCompleted(event: ExecutionCompletedEvent): void {
    this.isRunning.set(false);
    if (this.pollInterval) {
      clearInterval(this.pollInterval);
    }

    if (event.output) {
      this.output.set(event.output);
    }
    if (event.error) {
      this.error.set(event.error);
    }
    if (event.executionTime) {
      this.executionTime.set(event.executionTime);
    }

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

  clearLogs(): void {
    this.logs.set([]);
    this.output.set('');
    this.error.set('');
  }

  getStatusBadgeClass(status: JobStatus): string {
    switch (status) {
      case JobStatus.Running:
        return 'status-running';
      case JobStatus.Completed:
        return 'status-completed';
      case JobStatus.Failed:
      case JobStatus.Timeout:
        return 'status-failed';
      default:
        return 'status-pending';
    }
  }

  getStatusText(status: JobStatus): string {
    switch (status) {
      case JobStatus.Pending:
        return 'Ожидание';
      case JobStatus.Running:
        return 'Выполняется';
      case JobStatus.Completed:
        return 'Завершено';
      case JobStatus.Failed:
        return 'Ошибка';
      case JobStatus.Timeout:
        return 'Таймаут';
      default:
        return 'Неизвестно';
    }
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
}

