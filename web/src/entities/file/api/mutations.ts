import { useMutation, useQueryClient } from "@tanstack/react-query";
import { deleteFile, getListFilesQueryKey } from "@/shared/api/generated";

export function useDeleteFile() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (id: string) => deleteFile(id),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: getListFilesQueryKey() });
    },
  });
}
