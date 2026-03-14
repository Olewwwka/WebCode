import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { AdminService, ExecutionJob, JobLogs } from '../../services/admin.service';

@Component({
  selector: 'app-admin-logs',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './admin-logs.component.html',
  styleUrl: './admin-logs.component.scss'
})
export class AdminLogsComponent implements OnInit {
  private adminService = inject(AdminService);

  jobs: ExecutionJob[] = [];
  loading = false;
  page = 1;
  pageSize = 20;
  totalPages = 0;
  totalCount = 0;

  
  showLogsModal = false;
  selectedJob: ExecutionJob | null = null;
  jobLogs: JobLogs | null = null;
  logsLoading = false;

  ngOnInit(): void {
    this.loadJobs();
  }

  loadJobs(): void {
    this.loading = true;
    this.adminService.getJobs(this.page, this.pageSize).subscribe({
      next: (result) => {
        this.jobs = result.items;
        this.totalPages = result.totalPages;
        this.totalCount = result.totalCount;
        this.loading = false;
      },
      error: () => {
        this.loading = false;
      }
    });
  }

  openLogsModal(job: ExecutionJob): void {
    this.selectedJob = job;
    this.showLogsModal = true;
    this.loadJobLogs(job.id);
  }

  closeLogsModal(): void {
    this.showLogsModal = false;
    this.selectedJob = null;
    this.jobLogs = null;
  }

  loadJobLogs(jobId: string): void {
    this.logsLoading = true;
    this.adminService.getJobLogs(jobId).subscribe({
      next: (logs) => {
        this.jobLogs = logs;
        this.logsLoading = false;
      },
      error: () => {
        this.logsLoading = false;
      }
    });
  }

  deleteK8sJob(job: ExecutionJob): void {
    if (!job.kubernetesJobName) return;
    
    if (confirm(`Удалить K8s Job ${job.kubernetesJobName}?`)) {
      this.adminService.deleteK8sJob(job.id).subscribe({
        next: () => {
          this.loadJobs();
        }
      });
    }
  }

  prevPage(): void {
    if (this.page > 1) {
      this.page--;
      this.loadJobs();
    }
  }

  nextPage(): void {
    if (this.page < this.totalPages) {
      this.page++;
      this.loadJobs();
    }
  }

  formatDate(date: string): string {
    return new Date(date).toLocaleString('ru-RU');
  }

  getStatusClass(status: string): string {
    switch (status.toLowerCase()) {
      case 'completed': return 'success';
      case 'failed': return 'error';
      case 'running': return 'running';
      case 'pending': return 'pending';
      default: return '';
    }
  }

  getLanguageIcon(language: string): string {
    const icons: Record<string, string> = {
      'NodeJs': '🟢',
      'Python': '🐍',
      'CSharp': '🟣',
      'Java': '☕',
      'CPlusPlus': '🔵',
      'Go': '🐹',
      'Rust': '🦀'
    };
    return icons[language] || '📄';
  }
}
