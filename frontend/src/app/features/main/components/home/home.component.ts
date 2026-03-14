import { Component, ViewChild, signal, OnInit, effect, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router } from '@angular/router';
import { FriendsListComponent } from '../../../../shared/components/friend-list/friends-list.component';
import { FallingLettersComponent } from '../../../auth/components/falling-letters/falling-letters.component';
import { ProjectSearchComponent } from '../project-search/project-search.component';
import { CreateProjectComponent } from '../create-project/create-project.component';
import { ProjectService } from '../../services/project.service';
import { AuthService } from '../../../auth/services/auth.service';
import { ProjectDto, ProjectLanguage } from '../../models/project.dto';
import { ProjectMemberDto, ProjectMemberRole } from '../../models/member.dto';
import { forkJoin, of } from 'rxjs';
import { catchError } from 'rxjs/operators';

export interface UserProjectInfo {
  project: ProjectDto;
  memberCount: number;
  userRole: ProjectMemberRole | 'Owner';
  isOwner: boolean;
}

@Component({
  selector: 'app-home',
  standalone: true,
  imports: [CommonModule, FriendsListComponent, FallingLettersComponent, ProjectSearchComponent, CreateProjectComponent],
  templateUrl: './home.component.html',
  styleUrl: './home.component.scss'
})
export class HomeComponent implements OnInit {
  @ViewChild('createProjectModal') createProjectModal!: CreateProjectComponent;
  @ViewChild(ProjectSearchComponent) projectSearchComponent!: ProjectSearchComponent;

  private projectService = inject(ProjectService);
  private authService = inject(AuthService);
  private router = inject(Router);

  userProjects = signal<UserProjectInfo[]>([]);
  isLoading = signal<boolean>(false);

  constructor() {

    effect(() => {
      const currentUser = this.authService.currentUser();
      if (currentUser) {
        this.loadUserProjects();
      } else {
        this.userProjects.set([]);
      }
    });
  }

  ngOnInit(): void {
    const currentUser = this.authService.currentUser();
    if (currentUser) {
      this.loadUserProjects();
    }
  }

  openCreateProjectModal(): void {
    this.createProjectModal.openModal();
  }

  onProjectCreated(): void {

    if (this.projectSearchComponent) {
      this.projectSearchComponent.refreshProjects();
    }

    this.loadUserProjects();
  }

  private loadUserProjects(): void {
    const currentUser = this.authService.currentUser();
    if (!currentUser?.id) {
      this.userProjects.set([]);
      return;
    }

    this.isLoading.set(true);


    forkJoin({
      owned: this.projectService.getProjects({ ownerId: currentUser.id, page: 1, size: 100 }),
      member: this.projectService.getProjects({ memberId: currentUser.id, page: 1, size: 100 })
    }).subscribe({
      next: ({ owned, member }) => {

        const allProjects = [...owned.items, ...member.items];
        const uniqueProjects = allProjects.filter((project, index, self) =>
          index === self.findIndex(p => p.id === project.id)
        );


        if (uniqueProjects.length === 0) {
          this.userProjects.set([]);
          this.isLoading.set(false);
          return;
        }


        const memberRequests = uniqueProjects.map(project => 
          this.projectService.getMembers(project.id).pipe(
            catchError(() => of([] as ProjectMemberDto[])) 
          )
        );

        forkJoin(memberRequests).subscribe({
          next: (membersArrays) => {
            const projectInfos: UserProjectInfo[] = uniqueProjects.map((project, index) => {
              const isOwner = project.ownerId === currentUser.id;
              const members = membersArrays[index] || [];

              let userRole: ProjectMemberRole | 'Owner' = 'Owner';
              if (!isOwner) {
                const userMember = members.find(m => m.userId === currentUser.id);
                userRole = userMember?.role || 'Reader';
              }

              return {
                project,
                memberCount: members.length,
                userRole,
                isOwner
              };
            });

            this.userProjects.set(projectInfos);
            this.isLoading.set(false);
          },
          error: () => {

            const projectInfos: UserProjectInfo[] = uniqueProjects.map(project => {
              const isOwner = project.ownerId === currentUser.id;
              return {
                project,
                memberCount: 0,
                userRole: isOwner ? 'Owner' : 'Reader',
                isOwner
              };
            });

            this.userProjects.set(projectInfos);
            this.isLoading.set(false);
          }
        });
      },
      error: () => {
        this.isLoading.set(false);
      }
    });
  }

  getLanguageName(language: ProjectLanguage): string {
    const languages: { [key in ProjectLanguage]: string } = {
      [ProjectLanguage.CSharp]: 'C#',
      [ProjectLanguage.NodeJS]: 'Node.js',
      [ProjectLanguage.CPlus]: 'C++',
      [ProjectLanguage.Java]: 'Java',
      [ProjectLanguage.Python]: 'Python',
      [ProjectLanguage.Go]: 'Go',
      [ProjectLanguage.Rust]: 'Rust'
    };
    return languages[language] || 'Unknown';
  }

  getRoleName(role: ProjectMemberRole | 'Owner'): string {
    const roleNames: { [key: string]: string } = {
      'Owner': 'Владелец',
      'Admin': 'Администратор',
      'Contributor': 'Участник',
      'Reader': 'Читатель'
    };
    return roleNames[role] || role;
  }

  openProject(projectId: string): void {
    this.router.navigate(['/projects', projectId]);
  }
}