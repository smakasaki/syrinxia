import { defineConfig } from "orval";

export default defineConfig({
  syrinxia: {
    input: {
      target: "./openapi.json",
    },
    output: {
      target: "src/shared/api/generated/index.ts",
      schemas: "src/shared/api/generated/model",
      client: "react-query",
      override: {
        mutator: {
          path: "src/shared/api/orval-mutator.ts",
          name: "apiFetchMutator",
        },
        query: {
          useQuery: true,
          useMutation: true,
          signal: true,
          version: 5,
        },
      },
    },
  },
});
