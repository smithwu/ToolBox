export interface ToolboxToolItem {
  key: string
  title: string
  description: string
  route: string
  category: string
  badge: string
  summary: string
  tags: string[]
  icon: string
}

export const toolboxTools: ToolboxToolItem[] = [
  {
    key: 'yw-task',
    title: '业务任务创建',
    description: '根据业务类型、连接信息和业务名称生成业务任务，任务完成后可下载包含配置文件的压缩包。',
    route: '/tools/yw-task',
    category: '业务工具',
    badge: '已接入',
    summary: '创建业务任务并生成配置文件压缩包。',
    tags: ['业务配置', '任务生成', '文件下载'],
    icon: 'Bx',
  },
  {
    key: 'file-rename',
    title: '批量重命名',
    description: '为指定目录中的文件按规则统一命名，适合整理图片、素材和导出文件。',
    route: '/tools/file-rename',
    category: '文件工具',
    badge: '已接入',
    summary: '按目录、匹配规则和前缀快速生成重命名任务。',
    tags: ['目录选择', '批处理', '文件整理'],
    icon: 'Aa',
  },
  {
    key: 'task-demo',
    title: '示例任务',
    description: '用于验证任务创建、执行进度和实时反馈链路是否正常。',
    route: '/tools/task-demo',
    category: '任务工具',
    badge: '调试',
    summary: '创建模拟长任务，验证实时推送与取消流程。',
    tags: ['任务链路', '实时状态', '调试验证'],
    icon: 'Tx',
  },
  {
    key: 'task-monitor',
    title: '任务监控',
    description: '查看全部任务的状态、进度、结果和错误信息。',
    route: '/tools/task-monitor',
    category: '任务工具',
    badge: '常用',
    summary: '集中查看任务状态、进度、结果与失败信息。',
    tags: ['状态跟踪', '进度查看', '结果反馈'],
    icon: 'Go',
  },
  {
    key: 'path-picker',
    title: '路径选择',
    description: '为文件类工具提供目录选择、路径校验和快捷路径浏览能力。',
    route: '/tools/file-rename',
    category: '基础能力',
    badge: '基础',
    summary: '为文件类工具提供可复用的路径浏览与校验能力。',
    tags: ['路径校验', '目录浏览', '快捷路径'],
    icon: 'Fs',
  },
]
