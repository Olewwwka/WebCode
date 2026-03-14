import { Component, signal, OnInit, effect, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { ProjectService } from '../../services/project.service';
import { AuthService } from '../../../auth/services/auth.service';
import { ProjectDto } from '../../models/project.dto';
import { debounceTime, distinctUntilChanged, Subject, switchMap, forkJoin } from 'rxjs';

@Component({
  selector: 'app-project-search',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './project-search.component.html',
  styleUrl: './project-search.component.scss'
})
export class ProjectSearchComponent implements OnInit {
  searchQuery = signal<string>('');
  projects = signal<ProjectDto[]>([]);
  isLoading = signal<boolean>(false);
  private searchSubject = new Subject<string>();
  private projectService = inject(ProjectService);
  private authService = inject(AuthService);
  private router = inject(Router);


  refreshProjects(): void {
    if (this.searchQuery().trim().length >= 2) {
      this.searchSubject.next(this.searchQuery().trim());
    } else {
      this.loadUserProjects();
    }
  }

  constructor() {

    effect(() => {
      const currentUser = this.authService.currentUser();
      const isAuthenticated = this.authService.isAuthenticated();


      if (isAuthenticated || currentUser) {
        this.loadUserProjects();
      }
    });


    this.searchSubject.pipe(
      debounceTime(300),
      distinctUntilChanged(),
      switchMap((query: string) => {
        this.isLoading.set(true);
        const currentUser = this.authService.currentUser();

        if (!currentUser?.id) {

          return this.projectService.getProjects({
            search: query || undefined,
            isPublic: true,
            page: 1,
            size: 20
          });
        }


        return forkJoin({
          owned: this.projectService.getProjects({
            ownerId: currentUser.id,
            search: query || undefined,
            page: 1,
            size: 100
          }),
          member: this.projectService.getProjects({
            memberId: currentUser.id,
            search: query || undefined,
            page: 1,
            size: 100
          })
        });
      })
    ).subscribe({
      next: (result) => {
        if ('items' in result) {

          this.projects.set(result.items);
        } else {

          const allProjects = [...result.owned.items, ...result.member.items];
          const uniqueProjects = allProjects.filter((project, index, self) =>
            index === self.findIndex(p => p.id === project.id)
          );
          this.projects.set(uniqueProjects);
        }
        this.isLoading.set(false);
      },
      error: () => {
        this.isLoading.set(false);
      }
    });
  }

  ngOnInit(): void {

    this.loadUserProjects();
  }

  onSearchChange(query: string): void {
    this.searchQuery.set(query);
    if (query.trim().length >= 2) {

      this.searchSubject.next(query.trim());
    } else if (query.trim().length === 0) {

      this.loadUserProjects();
    } else {
      this.projects.set([]);
    }
  }

  private loadUserProjects(): void {
    const currentUser = this.authService.currentUser();

    if (!currentUser?.id) {

      this.loadPublicProjects();
      return;
    }

    this.isLoading.set(true);


    forkJoin({
      owned: this.projectService.getProjects({ ownerId: currentUser.id, page: 1, size: 100 }),
      member: this.projectService.getProjects({ memberId: currentUser.id, page: 1, size: 100 }),
      public: this.projectService.getProjects({ isPublic: true, page: 1, size: 100 })
    }).subscribe({
      next: ({ owned, member, public: publicProjects }) => {

        const allProjects = [...owned.items, ...member.items, ...publicProjects.items];

        const uniqueProjects = allProjects.filter((project, index, self) =>
          index === self.findIndex(p => p.id === project.id)
        );
        this.projects.set(uniqueProjects);
        this.isLoading.set(false);
      },
      error: () => {
        this.isLoading.set(false);
      }
    });
  }

  private loadPublicProjects(): void {
    this.isLoading.set(true);

    this.projectService.getProjects({
      isPublic: true,
      page: 1,
      size: 20
    }).subscribe({
      next: (result) => {
        this.projects.set(result.items);
        this.isLoading.set(false);
      },
      error: () => {
        this.isLoading.set(false);
      }
    });
  }

  openProject(projectId: string): void {
    this.router.navigate(['/projects', projectId]);
  }

  getLanguageName(language: number): string {
    const languages: { [key: number]: string } = {
      1: 'C#',
      2: 'Node.js',
      3: 'C++',
      4: 'Java'
    };
    return languages[language] || 'Unknown';
  }
}

