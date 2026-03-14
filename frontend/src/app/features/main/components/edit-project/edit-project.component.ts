import { Component, signal, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormGroup, Validators, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { ProjectService } from '../../services/project.service';
import { ProjectDto, UpdateProjectRequest } from '../../models/project.dto';
import { AuthService } from '../../../auth/services/auth.service';
import { TuiAlertService } from '@taiga-ui/core';

@Component({
  selector: 'app-edit-project',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  templateUrl: './edit-project.component.html',
  styleUrl: './edit-project.component.scss'
})
export class EditProjectComponent implements OnInit {
  editForm: FormGroup;
  project = signal<ProjectDto | null>(null);
  isLoading = signal<boolean>(false);
  isSaving = signal<boolean>(false);
  projectId: string = '';

  constructor(
    private fb: FormBuilder,
    private route: ActivatedRoute,
    private router: Router,
    private projectService: ProjectService,
    private authService: AuthService,
    private alerts: TuiAlertService
  ) {
    this.editForm = this.fb.group({
      name: ['', [Validators.required, Validators.minLength(2)]],
      description: [''],
      isPublic: [false]
    });
  }

  ngOnInit(): void {
    this.route.params.subscribe(params => {
      this.projectId = params['id'];
      this.loadProject();
    });
  }

  loadProject(): void {
    this.isLoading.set(true);
    this.projectService.getProjectById(this.projectId).subscribe({
      next: (project) => {
        this.project.set(project);

        if (!this.isOwner()) {
          this.alerts.open('У вас нет прав на редактирование этого проекта', { label: 'Ошибка' }).subscribe();
          this.router.navigate(['/projects', this.projectId]);
          return;
        }

        this.editForm.patchValue({
          name: project.name,
          description: project.description || '',
          isPublic: project.isPublic
        });
        this.isLoading.set(false);
      },
      error: (error) => {
        console.error('Error loading project:', error);
        this.alerts.open('Ошибка загрузки проекта', { label: 'Ошибка' }).subscribe();
        this.isLoading.set(false);
        if (error.status === 404) {
          this.router.navigate(['/home']);
        } else {
          this.router.navigate(['/projects', this.projectId]);
        }
      }
    });
  }

  isOwner(): boolean {
    const project = this.project();
    const currentUser = this.authService.currentUser();
    return project !== null && currentUser !== null && project.ownerId === currentUser.id;
  }

  onSubmit(): void {
    if (this.editForm.invalid) {
      Object.values(this.editForm.controls).forEach(control => {
        if (control.invalid) {
          control.markAsDirty();
          control.updateValueAndValidity({ onlySelf: true });
        }
      });
      return;
    }

    const project = this.project();
    if (!project) {
      return;
    }

    this.isSaving.set(true);
    const formValue = this.editForm.value;



    const updateData: any = {};

    if (formValue.name !== project.name) {
      updateData.name = formValue.name;
    }
    if (formValue.description !== (project.description || '')) {

      updateData.description = formValue.description && formValue.description.trim() 
        ? formValue.description.trim() 
        : null;
    }
    if (formValue.isPublic !== project.isPublic) {
      updateData.isPublic = formValue.isPublic;
    }


    if (Object.keys(updateData).length === 0) {
      this.alerts.open('Изменения не обнаружены', { label: 'Информация' }).subscribe();
      this.isSaving.set(false);
      return;
    }

    this.projectService.updateProject(this.projectId, updateData).subscribe({
      next: (updatedProject) => {
        this.alerts.open('Проект успешно обновлен', { label: 'Успех' }).subscribe();
        this.isSaving.set(false);
        this.router.navigate(['/projects', this.projectId]);
      },
      error: (error) => {
        console.error('Error updating project:', error);
        this.alerts.open(
          error.error?.message || 'Ошибка при обновлении проекта',
          { label: 'Ошибка' }
        ).subscribe();
        this.isSaving.set(false);
      }
    });
  }

  cancel(): void {
    this.router.navigate(['/projects', this.projectId]);
  }

  get name() {
    return this.editForm.get('name');
  }

  get description() {
    return this.editForm.get('description');
  }

  get isPublic() {
    return this.editForm.get('isPublic');
  }
}

