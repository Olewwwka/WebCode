import { Component, signal, Output, EventEmitter } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormGroup, Validators, ReactiveFormsModule } from '@angular/forms';
import { ProjectService } from '../../services/project.service';
import { CreateProjectRequest, ProjectLanguage } from '../../models/project.dto';
import { TuiAlertService } from '@taiga-ui/core';
import { Router } from '@angular/router';

@Component({
  selector: 'app-create-project',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  templateUrl: './create-project.component.html',
  styleUrl: './create-project.component.scss'
})
export class CreateProjectComponent {
  @Output() projectCreated = new EventEmitter<void>();
  @Output() close = new EventEmitter<void>();

  createForm: FormGroup;
  isLoading = signal(false);
  isModalOpen = signal(false);

  languages = [
    { value: ProjectLanguage.CSharp, label: 'C#' },
    { value: ProjectLanguage.NodeJS, label: 'Node.js' },
    { value: ProjectLanguage.Python, label: 'Python' },
    { value: ProjectLanguage.Java, label: 'Java' },
    { value: ProjectLanguage.Go, label: 'Go' }
  ];

  constructor(
    private fb: FormBuilder,
    private projectService: ProjectService,
    private alerts: TuiAlertService,
    private router: Router
  ) {
    this.createForm = this.fb.group({
      name: ['', [Validators.required, Validators.minLength(2)]],
      description: [''],
      language: [ProjectLanguage.CSharp, [Validators.required]],
      isPublic: [false]
    });
  }

  openModal(): void {
    this.isModalOpen.set(true);
    this.createForm.reset({
      name: '',
      description: '',
      language: ProjectLanguage.CSharp,
      isPublic: false
    });
  }

  closeModal(): void {
    this.isModalOpen.set(false);
    this.createForm.reset();
    this.close.emit();
  }

  onSubmit(): void {
    if (this.createForm.invalid) {
      Object.values(this.createForm.controls).forEach(control => {
        if (control.invalid) {
          control.markAsDirty();
          control.updateValueAndValidity({ onlySelf: true });
        }
      });
      return;
    }

    this.isLoading.set(true);
    const formValue = this.createForm.value;
    const projectData: CreateProjectRequest = {
      name: formValue.name,
      description: formValue.description || undefined,
      
      language: Number(formValue.language),
      isPublic: formValue.isPublic
    };

    this.projectService.createProject(projectData).subscribe({
      next: (project) => {
        this.alerts.open('Проект успешно создан!', { label: 'Успех' }).subscribe();
        this.isLoading.set(false);
        this.closeModal();
        this.projectCreated.emit();
        
        this.router.navigate(['/projects', project.id]);
      },
      error: (error: any) => {
        this.alerts.open(
          error.error?.message || 'Ошибка при создании проекта',
          { label: 'Ошибка' }
        ).subscribe();
        this.isLoading.set(false);
      }
    });
  }

  get name() {
    return this.createForm.get('name');
  }

  get description() {
    return this.createForm.get('description');
  }

  get language() {
    return this.createForm.get('language');
  }

  get isPublic() {
    return this.createForm.get('isPublic');
  }
}

