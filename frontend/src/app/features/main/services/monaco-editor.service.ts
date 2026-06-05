import { Injectable } from '@angular/core';
import loader from '@monaco-editor/loader';
import { Theme } from '../../../core/services/theme.service';

export interface MonacoEditorInstance {
  getValue(): string;
  setValue(value: string): void;
  getModel(): any;
  onDidChangeModelContent(callback: () => void): { dispose(): void };
  dispose(): void;
}

@Injectable({
  providedIn: 'root',
})
export class MonacoEditorService {
  private monacoPromise: Promise<any> | null = null;

  constructor() {
    this.configureLoader();
    this.monacoPromise = loader.init().then(monaco => {
      monaco.editor.setTheme('vs-dark');
      return monaco;
    });
  }

  async getMonaco(): Promise<any> {
    if (!this.monacoPromise) {
      this.configureLoader();
      this.monacoPromise = loader.init().then(monaco => {
        monaco.editor.setTheme('vs-dark');
        return monaco;
      });
    }

    return this.monacoPromise;
  }

  getThemeName(theme: Theme): string {
    return theme === 'light' ? 'vs' : 'vs-dark';
  }

  setTheme(theme: Theme): void {
    this.getMonaco().then(monaco => {
      monaco.editor.setTheme(this.getThemeName(theme));
    });
  }

  getLanguageFromFileName(fileName: string): string {
    const extension = fileName.split('.').pop()?.toLowerCase() || '';
    const languageMap: { [key: string]: string } = {
      cs: 'csharp',
      csx: 'csharp',
      js: 'javascript',
      jsx: 'javascript',
      ts: 'typescript',
      tsx: 'typescript',
      py: 'python',
      java: 'java',
      cpp: 'cpp',
      cxx: 'cpp',
      cc: 'cpp',
      c: 'c',
      h: 'c',
      hpp: 'cpp',
      go: 'go',
      rs: 'rust',
      php: 'php',
      rb: 'ruby',
      swift: 'swift',
      kt: 'kotlin',
      scala: 'scala',
      r: 'r',
      sql: 'sql',
      html: 'html',
      htm: 'html',
      css: 'css',
      scss: 'scss',
      sass: 'scss',
      less: 'less',
      json: 'json',
      jsonc: 'jsonc',
      xml: 'xml',
      yaml: 'yaml',
      yml: 'yaml',
      md: 'markdown',
      markdown: 'markdown',
      sh: 'shell',
      bash: 'shell',
      zsh: 'shell',
      ps1: 'powershell',
      dockerfile: 'dockerfile',
      makefile: 'makefile',
      txt: 'plaintext',
    };
    const lowerFileName = fileName.toLowerCase();

    if (lowerFileName === 'dockerfile') return 'dockerfile';
    if (lowerFileName === 'makefile') return 'makefile';

    return languageMap[extension] || 'plaintext';
  }

  private configureLoader(): void {
    loader.config({
      paths: {
        vs: '/assets/monaco-editor/min/vs',
      },
    });
  }
}
