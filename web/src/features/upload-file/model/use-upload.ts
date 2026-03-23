import { useCallback, useState } from "react";
import { useQueryClient } from "@tanstack/react-query";
import { getListFilesQueryKey, getUploadFileUrl } from "@/shared/api/generated";
import { API_URL } from "@/shared/api/client";

interface UploadState {
  progress: number;
  uploading: boolean;
  error: string | null;
}

interface UseUploadReturn extends UploadState {
  upload: (file: File) => Promise<string | null>;
}

export function useUpload(): UseUploadReturn {
  const queryClient = useQueryClient();
  const [state, setState] = useState<UploadState>({
    progress: 0,
    uploading: false,
    error: null,
  });

  const upload = useCallback(
    (file: File): Promise<string | null> => {
      return new Promise((resolve) => {
        const formData = new FormData();
        formData.append("file", file);

        const xhr = new XMLHttpRequest();
        xhr.withCredentials = true;

        xhr.upload.addEventListener("progress", (e) => {
          if (e.lengthComputable) {
            setState((s) => ({ ...s, progress: Math.round((e.loaded / e.total) * 100) }));
          }
        });

        xhr.addEventListener("load", () => {
          if (xhr.status === 201 || xhr.status === 200) {
            const data = JSON.parse(xhr.responseText) as { id: string };
            setState({ progress: 100, uploading: false, error: null });
            void queryClient.invalidateQueries({ queryKey: getListFilesQueryKey() });
            resolve(data.id);
          } else {
            let msg = "Upload failed";
            try {
              const data = JSON.parse(xhr.responseText) as { message?: string };
              if (data.message) msg = data.message;
            } catch {
              // ignore
            }
            setState({ progress: 0, uploading: false, error: msg });
            resolve(null);
          }
        });

        xhr.addEventListener("error", () => {
          setState({ progress: 0, uploading: false, error: "Network error" });
          resolve(null);
        });

        xhr.open("POST", `${API_URL}${getUploadFileUrl()}`);
        setState({ progress: 0, uploading: true, error: null });
        xhr.send(formData);
      });
    },
    [queryClient],
  );

  return { ...state, upload };
}
