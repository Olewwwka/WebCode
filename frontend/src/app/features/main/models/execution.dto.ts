export enum ExecutionLanguage {
  NodeJs = 'NodeJs',
  Python = 'Python',
  CSharp = 'CSharp',
  Java = 'Java',
  CPlusPlus = 'CPlusPlus',
  Go = 'Go',
  Rust = 'Rust'
}

export enum JobStatus {
  Pending = 'Pending',
  Running = 'Running',
  Completed = 'Completed',
  Failed = 'Failed',
  Timeout = 'Timeout'
}

export interface ResourceLimitsDto {
  cpu?: string;
  memory?: string;
  timeoutSeconds?: number;
}

export interface CreateExecutionJobRequest {
  language: ExecutionLanguage;
  code?: string;
  useProjectFiles: boolean;
  entryPoint?: string; 
  input?: string;
  timeoutSeconds?: number;
  resourceLimits?: ResourceLimitsDto;
}

export interface ExecutionJobDto {
  id: string;
  projectId: string;
  userId: string;
  language: ExecutionLanguage;
  code?: string;
  filePath?: string;
  status: JobStatus;
  output?: string;
  error?: string;
  exitCode: number;
  executionTime: string; 
  createdAt: string;
  startedAt?: string;
  completedAt?: string;
}

