export type FileStatus = "Uploading" | "Analyzing" | "Ready" | "Failed";
export type JobStatus = "Pending" | "InProgress" | "Completed" | "Failed" | "Cancelled";
export type JobType = "TRANSCODE" | "NORMALIZE";

interface AudioFileBase {
  id: string;
  originalFilename: string;
  status: FileStatus;
  durationSec: number | null;
  fileSizeBytes: number | null;
  createdAt: string;
}

export interface AudioFile extends AudioFileBase {
  peaks: number[] | null;
}

export interface AudioFileDetail extends AudioFileBase {
  sampleRate: number | null;
  channels: number | null;
  bitrate: number | null;
  codec: string | null;
  loudnessLufs: number | null;
  truePeakDb: number | null;
  lra: number | null;
  meanVolumeDb: number | null;
  maxVolumeDb: number | null;
  /** JSON-encoded float array from the server */
  peaks: string | null;
  waveformDone: boolean;
  analysisDone: boolean;
  spectrogramDone: boolean;
  jobs: Job[];
}

export interface Job {
  id: string;
  audioFileId: string;
  userId: string;
  type: JobType;
  status: JobStatus;
  params: Record<string, unknown>;
  outputS3Key: string | null;
  errorMessage: string | null;
  createdAt: string;
  updatedAt: string;
  startedAt: string | null;
  completedAt: string | null;
  failedAt: string | null;
  deletedAt: string | null;
}

export interface FilesListResponse {
  items: AudioFile[];
  total: number;
  page: number;
  pageSize: number;
  totalPages: number;
}

export interface UploadResponse {
  id: string;
  status: "Analyzing";
  originalFilename: string;
  fileSizeBytes: number;
  createdAt: string;
}

export interface AuthUser {
  id: string;
  username: string;
  role: string;
}

export interface AnalyticsSnapshot {
  lock: boolean;
  totalFiles: number;
  readyFiles: number;
  failedFiles: number;
  totalJobs: number;
  completedJobs: number;
  failedJobs: number;
  cancelledJobs: number;
  avgWaveformDurationMs: number;
  avgAnalysisDurationMs: number;
  avgSpectrogramDurationMs: number;
  avgTranscodeDurationMs: number;
  avgNormalizeDurationMs: number;
  /** JSON-encoded Record<string, number> */
  jobsByCodec: string;
  /** JSON-encoded Record<string, number> */
  jobsByType: string;
  avgAudioDurationSec: number;
  snapshotAt: string;
}

export interface TranscodeParams {
  format: "mp3" | "ogg" | "wav";
  bitrate: string;
}

export interface NormalizeParams {
  targetLufs: number;
  truePeak: number;
}

export type CreateJobBody =
  | { type: "TRANSCODE"; params: TranscodeParams }
  | { type: "NORMALIZE"; params: NormalizeParams };
