import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { AdminService, AdminProject } from '../../services/admin.service';

@Component({
  selector: 'app-admin-projects',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './admin-projects.component.html',
  styleUrl: './admin-projects.component.scss'
})
export class AdminProjectsComponent implements OnInit {
  private adminService = inject(AdminService);

  projects: AdminProject[] = [];
  loading = false;
  page = 1;
  pageSize = 20;
  totalPages = 0;
  totalCount = 0;
  search = '';
  includeDeleted = false;


  showDeleteModal = false;
  selectedProject: AdminProject | null = null;

  ngOnInit(): void {
    this.loadProjects();
  }

  loadProjects(): void {
    this.loading = true;
    this.adminService.getProjects(this.page, this.pageSize, this.search || undefined, this.includeDeleted).subscribe({
      next: (result) => {
        this.projects = result.items;
        this.totalPages = result.totalPages;
        this.totalCount = result.totalCount;
        this.loading = false;
      },
      error: () => {
        this.loading = false;
      }
    });
  }

  onSearch(): void {
    this.page = 1;
    this.loadProjects();
  }

  openDeleteModal(project: AdminProject): void {
    this.selectedProject = project;
    this.showDeleteModal = true;
  }

  closeDeleteModal(): void {
    this.showDeleteModal = false;
    this.selectedProject = null;
  }

  deleteProject(): void {
    if (!this.selectedProject) return;

    this.adminService.deleteProject(this.selectedProject.id).subscribe({
      next: () => {
        this.loadProjects();
        this.closeDeleteModal();
      }
    });
  }

  prevPage(): void {
    if (this.page > 1) {
      this.page--;
      this.loadProjects();
    }
  }

  nextPage(): void {
    if (this.page < this.totalPages) {
      this.page++;
      this.loadProjects();
    }
  }

  formatDate(date: string): string {
    return new Date(date).toLocaleString('ru-RU');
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
