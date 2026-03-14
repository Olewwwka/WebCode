import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { ProjectInviteDto, AcceptInviteRequest, InviteProjectRequest } from '../models/invite.dto';
import { ProjectMemberDto } from '../models/member.dto';

@Injectable({
  providedIn: 'root'
})
export class InviteService {
  private readonly API_URL = 'http://localhost:5000/api/v1';

  constructor(private http: HttpClient) {}

  acceptInvite(request: AcceptInviteRequest): Observable<ProjectMemberDto> {
    return this.http.post<ProjectMemberDto>(`${this.API_URL}/projects/invites/accept`, request);
  }

  inviteToProject(projectId: string, request: InviteProjectRequest): Observable<ProjectInviteDto> {
    return this.http.post<ProjectInviteDto>(`${this.API_URL}/projects/invites/project/${projectId}`, request);
  }

  getOutgoingInvites(projectId: string): Observable<ProjectInviteDto[]> {
    const params = new HttpParams().set('projectId', projectId);
    return this.http.get<ProjectInviteDto[]>(`${this.API_URL}/projects/invites/outgoing`, { params });
  }

  cancelInvite(inviteId: string): Observable<void> {
    return this.http.delete<void>(`${this.API_URL}/projects/invites/${inviteId}`);
  }

  declineInvite(inviteId: string): Observable<void> {
    return this.http.post<void>(`${this.API_URL}/projects/invites/${inviteId}/decline`, {});
  }

  getIncomingInvites(): Observable<ProjectInviteDto[]> {
    return this.http.get<ProjectInviteDto[]>(`${this.API_URL}/projects/invites/incoming`);
  }
}
