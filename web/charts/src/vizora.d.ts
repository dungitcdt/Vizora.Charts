export function connectClient(host: HTMLElement, invoke: (method: string, ...args: any[]) => unknown): () => void;
export function render(host: HTMLElement, frame: object, animate: boolean, version: number, entering: boolean): void;
export function download(host: HTMLElement, name?: string): void;
export function replay(host: HTMLElement): void;
