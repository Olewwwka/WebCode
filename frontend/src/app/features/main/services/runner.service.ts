import { Injectable } from '@angular/core';
import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Observable } from 'rxjs';
import { ExecutionJobDto, CreateExecutionJobRequest, ResourceLimitsDto } from '../models/execution.dto';

@Injectable({
  providedIn: 'root'
})
export class RunnerService {
  private readonly API_URL = 'http://localhost:5000'; 
  private readonly ACCESS_TOKEN_KEY = 'access_token';

  constructor(private http: HttpClient) {}

  private getHeaders(): HttpHeaders {
    const token = localStorage.getItem(this.ACCESS_TOKEN_KEY);
    const headers = new HttpHeaders({
      'Content-Type': 'application/json',
      ...(token ? { 'Authorization': `Bearer ${token}` } : {})
    });
    return headers;
  }

  
  createExecutionJob(projectId: string, request: CreateExecutionJobRequest): Observable<ExecutionJobDto> {
    return this.http.post<ExecutionJobDto>(
      `${this.API_URL}/api/v1/projects/${projectId}/executions`,
      request,
      { headers: this.getHeaders() }
    );
  }

  
  getExecutionJob(projectId: string, jobId: string): Observable<ExecutionJobDto> {
    return this.http.get<ExecutionJobDto>(
      `${this.API_URL}/api/v1/projects/${projectId}/executions/${jobId}`,
      { headers: this.getHeaders() }
    );
  }
}

