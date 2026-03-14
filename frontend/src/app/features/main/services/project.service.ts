import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable, catchError, of } from 'rxjs';
import { ProjectDto, PagedResultDto, GetProjectsFilters, CreateProjectRequest, UpdateProjectRequest } from '../models/project.dto';
import { ProjectMemberDto, AddMemberRequest, UpdateMemberRoleRequest } from '../models/member.dto';
import { ProjectHistoryDto } from '../models/history.dto';

@Injectable({
  providedIn: 'root'
})
export class ProjectService {
  private readonly API_URL = 'http://localhost:5000/api/v1';

  constructor(private http: HttpClient) {}

  getProjects(filters: GetProjectsFilters = {}): Observable<PagedResultDto<ProjectDto>> {
    let params = new HttpParams();

    if (filters.ownerId) {
      params = params.set('ownerId', filters.ownerId);
    }
    if (filters.memberId) {
      params = params.set('memberId', filters.memberId);
    }
    if (filters.search) {
      params = params.set('search', filters.search);
    }
    if (filters.isPublic !== undefined) {
      params = params.set('isPublic', filters.isPublic.toString());
    }
    if (filters.page) {
      params = params.set('page', filters.page.toString());
    }
    if (filters.size) {
      params = params.set('size', filters.size.toString());
    }

    return this.http.get<PagedResultDto<ProjectDto>>(`${this.API_URL}/projects`, { params }).pipe(
      catchError((error) => {
        console.error('Get projects error:', error);
        return of({
          items: [],
          totalCount: 0,
          page: 1,
          pageSize: 20,
          totalPages: 0,
          hasNextPage: false,
          hasPreviousPage: false
        });
      })
    );
  }

  getProjectById(id: string): Observable<ProjectDto> {
    return this.http.get<ProjectDto>(`${this.API_URL}/projects/${id}`).pipe(
      catchError((error) => {
        console.error('Get project error:', error);
        throw error;
      })
    );
  }

  createProject(data: CreateProjectRequest): Observable<ProjectDto> {
    return this.http.post<ProjectDto>(`${this.API_URL}/projects`, data).pipe(
      catchError((error) => {
        console.error('Create project error:', error);
        throw error;
      })
    );
  }

  updateProject(id: string, data: UpdateProjectRequest): Observable<ProjectDto> {
    return this.http.patch<ProjectDto>(`${this.API_URL}/projects/${id}`, data).pipe(
      catchError((error) => {
        console.error('Update project error:', error);
        throw error;
      })
    );
  }

  deleteProject(id: string): Observable<void> {
    return this.http.delete<void>(`${this.API_URL}/projects/${id}`).pipe(
      catchError((error) => {
        console.error('Delete project error:', error);
        throw error;
      })
    );
  }


  getMembers(projectId: string): Observable<ProjectMemberDto[]> {
    return this.http.get<ProjectMemberDto[]>(`${this.API_URL}/projects/${projectId}/members`).pipe(
      catchError((error) => {
        console.error('Get members error:', error);
        throw error;
      })
    );
  }

  addMember(projectId: string, data: AddMemberRequest): Observable<ProjectMemberDto> {
    return this.http.post<ProjectMemberDto>(`${this.API_URL}/projects/${projectId}/members`, data).pipe(
      catchError((error) => {
        console.error('Add member error:', error);
        throw error;
      })
    );
  }

  removeMember(projectId: string, userId: string): Observable<void> {
    return this.http.delete<void>(`${this.API_URL}/projects/${projectId}/members/${userId}`).pipe(
      catchError((error) => {
        console.error('Remove member error:', error);
        throw error;
      })
    );
  }

  leaveProject(projectId: string): Observable<void> {
    return this.http.post<void>(`${this.API_URL}/projects/${projectId}/members/leave`, {}).pipe(
      catchError((error) => {
        console.error('Leave project error:', error);
        throw error;
      })
    );
  }

  updateMemberRole(projectId: string, userId: string, data: UpdateMemberRoleRequest): Observable<ProjectMemberDto> {
    return this.http.patch<ProjectMemberDto>(`${this.API_URL}/projects/${projectId}/members/${userId}/role`, data).pipe(
      catchError((error) => {
        console.error('Update member role error:', error);
        throw error;
      })
    );
  }


  getProjectHistory(projectId: string, limit: number = 50): Observable<ProjectHistoryDto[]> {
    const params = new HttpParams().set('limit', limit.toString());
    return this.http.get<ProjectHistoryDto[]>(`${this.API_URL}/projects/${projectId}/history`, { params }).pipe(
      catchError((error) => {
        console.error('Get project history error:', error);
        throw error;
      })
    );
  }


  sendNotificationToMembers(projectId: string, title: string, message: string): Observable<{ message: string }> {
    return this.http.post<{ message: string }>(`${this.API_URL}/projects/${projectId}/notifications`, { title, message }).pipe(
      catchError((error) => {
        console.error('Send notification error:', error);
        throw error;
      })
    );
  }
}

