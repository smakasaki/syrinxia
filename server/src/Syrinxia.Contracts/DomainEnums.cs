namespace Syrinxia.Messages;

public enum FileStatus { Uploading, Analyzing, Ready, Failed }

public enum JobType { Transcode, Normalize }

public enum JobStatus { Pending, InProgress, Completed, Failed, Cancelled }
