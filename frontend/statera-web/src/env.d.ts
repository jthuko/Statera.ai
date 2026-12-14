interface ImportMetaEnv {
  readonly VITE_MARKETING_ONLY?: string;
  readonly VITE_API_BASE_URL?: string;
}
interface ImportMeta {
  readonly env: ImportMetaEnv;
}
