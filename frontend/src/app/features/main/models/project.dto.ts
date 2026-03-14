export interface ProjectDto {
  id: string;
  ownerId: string;
  name: string;
  description?: string;
  language: ProjectLanguage;
  isPublic: boolean;
  createdAt: string;
  updatedAt: string;
}

export enum ProjectLanguage {
  CSharp = 1,
  NodeJS = 2,
  CPlus = 3,
  Java = 4,
  Python = 5,
  Go = 6,
  Rust = 7
}

export interface PagedResultDto<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
  hasNextPage: boolean;
  hasPreviousPage: boolean;
}

export interface GetProjectsFilters {
  ownerId?: string;
  memberId?: string;
  search?: string;
  isPublic?: boolean;
  page?: number;
  size?: number;
}

export interface CreateProjectRequest {
  name: string;
  description?: string;
  language: ProjectLanguage;
  isPublic: boolean;
}

export interface UpdateProjectRequest {
  name?: string;
  description?: string;
  language?: ProjectLanguage;
  isPublic?: boolean;
}
