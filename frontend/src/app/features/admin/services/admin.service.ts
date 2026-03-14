import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface AdminUser {
  id: string;
  name: string;
  email: string;
  photoPath?: string;
  isOnline: boolean;
  lastOnline: string;
  isBanned: boolean;
  banReason?: string;
  role: string;
}

export interface AdminProject {
  id: string;
  name: string;
  description?: string;
  language: string;
  isPublic: boolean;
  ownerId: string;
  createdAt: string;
  isDeleted?: boolean;
}

export interface ExecutionJob {
  id: string;
  projectId: string;
  userId: string;
  language: string;
  status: string;
  kubernetesJobName?: string;
  output?: string;
  errorOutput?: string;
  exitCode?: number;
  createdAt: string;
}

export interface JobLogs {
  jobId: string;
  kubernetesJobName?: string;
  status: string;
  output?: string;
  errorOutput?: string;
  containerLogs: string[];
}

export interface JobStatus {
  jobId: string;
  kubernetesJobName?: string;
  podName?: string;
  dbStatus: string;
  k8sStatus: string;
  exitCode?: number;
}

export interface Role {
  id: string;
  name: string;
}

@Injectable({
  providedIn: 'root'
})
export class AdminService {
  private readonly IDENTITY_API = 'http://localhost:5000/api/admin';
  private readonly PROJECT_API = 'http://localhost:5002/api/v1/admin';
  private readonly RUNNER_API = 'http://localhost:5004/api/v1/admin';

  constructor(private http: HttpClient) {}


  getUsers(page = 1, size = 20): Observable<PagedResult<AdminUser>> {
    const params = new HttpParams()
      .set('page', page)
      .set('size', size);
    return this.http.get<PagedResult<AdminUser>>(`${this.IDENTITY_API}/users`, { params });
  }

  banUser(userId: string, isBanned: boolean, reason?: string): Observable<any> {
    return this.http.put(`${this.IDENTITY_API}/users/${userId}/ban`, { isBanned, reason });
  }

  setUserRole(userId: string, roleName: string): Observable<any> {
    return this.http.put(`${this.IDENTITY_API}/users/${userId}/role`, { roleName });
  }

  getRoles(): Observable<Role[]> {
    return this.http.get<Role[]>(`${this.IDENTITY_API}/users/roles`);
  }


  getProjects(page = 1, size = 20, search?: string, includeDeleted = false): Observable<PagedResult<AdminProject>> {
    let params = new HttpParams()
      .set('page', page)
      .set('size', size)
      .set('includeDeleted', includeDeleted);

    if (search) {
      params = params.set('search', search);
    }

    return this.http.get<PagedResult<AdminProject>>(`${this.PROJECT_API}/projects`, { params });
  }

  deleteProject(projectId: string): Observable<void> {
    return this.http.delete<void>(`${this.PROJECT_API}/projects/${projectId}`);
  }


  getJobs(page = 1, size = 20): Observable<PagedResult<ExecutionJob>> {
    const params = new HttpParams()
      .set('page', page)
      .set('size', size);
    return this.http.get<PagedResult<ExecutionJob>>(`${this.RUNNER_API}/executions/jobs`, { params });
  }

  getJobLogs(jobId: string): Observable<JobLogs> {
    return this.http.get<JobLogs>(`${this.RUNNER_API}/executions/jobs/${jobId}/logs`);
  }

  getJobStatus(jobId: string): Observable<JobStatus> {
    return this.http.get<JobStatus>(`${this.RUNNER_API}/executions/jobs/${jobId}/status`);
  }

  deleteK8sJob(jobId: string): Observable<void> {
    return this.http.delete<void>(`${this.RUNNER_API}/executions/jobs/${jobId}/k8s`);
  }
}
