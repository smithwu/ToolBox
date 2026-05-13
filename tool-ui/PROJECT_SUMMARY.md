# Tool UI 项目总结

## 📋 项目概述

**项目名称**: tool-ui  
**版本**: 0.0.0  
**技术栈**: Vue 3 + TypeScript + Vite  
**包管理器**: pnpm

---

## 📁 项目目录结构

```
tool-ui/
├── .vscode/                      # VS Code 配置
│   ├── extensions.json          # 推荐扩展（Volar, Prettier）
│   └── settings.json            # 编辑器配置（自动格式化）
├── public/                       # 静态资源
├── src/                          # 源代码目录
│   ├── assets/                  # 资源文件（图片、字体等）
│   ├── components/              # 公共组件
│   ├── router/                  # 路由配置
│   │   └── index.ts            # Vue Router 配置
│   ├── types/                   # TypeScript 类型定义（全局共享）
│   │   ├── index.ts            # 类型统一导出
│   │   ├── api.ts              # API 响应类型
│   │   ├── common.ts           # 通用工具类型
│   │   ├── router.ts           # 路由元信息类型
│   │   └── user.ts             # 用户相关类型
│   ├── views/                   # 页面组件
│   │   ├── Home.vue            # 首页
│   │   └── About.vue           # 关于页面
│   ├── App.vue                  # 根组件
│   ├── main.ts                  # 应用入口
│   └── style.css                # 全局样式
├── .gitignore                   # Git 忽略配置
├── .prettierrc                  # Prettier 格式化配置
├── .prettierignore              # Prettier 忽略文件
├── index.html                   # HTML 入口
├── package.json                 # 项目依赖配置
├── pnpm-lock.yaml              # 依赖锁定文件
├── tsconfig.json               # TypeScript 配置
├── tsconfig.app.json           # 应用 TypeScript 配置
├── tsconfig.node.json          # Node TypeScript 配置
└── vite.config.ts              # Vite 构建配置
```

---

## 🛠️ 技术栈与工具

### 核心框架

- **Vue 3** `^3.5.32` - 渐进式 JavaScript 框架
- **TypeScript** `~6.0.2` - JavaScript 的超集，提供类型安全
- **Vite** `^8.0.10` - 下一代前端构建工具

### UI 框架

- **Ant Design Vue Next** `^1.2.2` - 企业级 UI 组件库
- **Tailwind CSS** `^4.2.4` - 实用优先的 CSS 框架
- **@tailwindcss/vite** `^4.2.4` - Tailwind CSS Vite 插件
- **@antdv-next/tailwind** `^1.0.2` - Ant Design 与 Tailwind 集成

### 路由与状态管理

- **Vue Router** `^4.6.4` - Vue 官方路由管理器

### HTTP 客户端

- **Axios** `^0.21.1` - 基于 Promise 的 HTTP 客户端

### 工具库

- **es-toolkit** `^1.46.1` - 现代化的 JavaScript 工具库（Lodash 替代品）
  - 更小的体积
  - 更好的 TypeScript 支持
  - 更快的性能

### 开发工具

- **Prettier** `^3.8.3` - 代码格式化工具
- **vue-tsc** `^3.2.7` - Vue 的 TypeScript 类型检查工具
- **@vitejs/plugin-vue** `^6.0.6` - Vue 3 的 Vite 插件
- **Vite DevTools** - Vite 内置开发者工具
  - 热模块替换（HMR）
  - 源码映射（Source Maps）
  - 性能分析
  - 依赖预构建可视化

---

## 📜 NPM 脚本命令

```bash
# 开发服务器
pnpm dev

# 构建生产版本
pnpm build

# 预览生产构建
pnpm preview

# 格式化代码
pnpm format

# 检查代码格式
pnpm format:check
```

---

## 🎨 代码风格配置

### Prettier 配置

- **不使用分号** (`semi: false`)
- **使用单引号** (`singleQuote: true`)
- **每行最大 100 字符** (`printWidth: 100`)
- **2 空格缩进** (`tabWidth: 2`)
- **ES5 尾随逗号** (`trailingComma: 'es5'`)
- **LF 换行符** (`endOfLine: 'lf'`)
- **箭头函数单参数省略括号** (`arrowParens: 'avoid'`)

### VS Code 配置

- **保存时自动格式化** (`editor.formatOnSave: true`)
- **默认格式化工具**: Prettier

---

## 📦 TypeScript 类型组织

### 类型组织策略：混合方式

#### 全局共享类型 (`src/types/`)

用于存放项目中多处使用的通用类型定义：

**`api.ts`** - API 相关类型

```typescript
;-ApiResponse <
  T > // 标准 API 响应
  -ApiError - // API 错误
    ApiListResponse<T> // 列表响应
```

**`common.ts`** - 通用工具类型

```typescript
;-Pagination - // 分页信息
  Status - // 状态类型
  SelectOption - // 选择器选项
  Nullable <
  T > // 可空类型
  -Optional<T> // 可选类型
```

**`user.ts`** - 用户相关类型

```typescript
;-User - // 用户信息
  UserRole - // 用户角色
  LoginParams - // 登录参数
  LoginResponse // 登录响应
```

**`router.ts`** - 路由相关类型

```typescript
;-RouteMeta - // 路由元信息
  AppRouteRecordRaw // 应用路由记录
```

**`index.ts`** - 统一导出

```typescript
// 导出所有类型，方便导入
export * from './common'
export * from './api'
export * from './user'
export * from './router'
```

#### 模块专用类型

对于特定模块或组件专用的类型，建议在模块内创建 `types.ts` 文件：

```
src/
├── api/
│   └── types.ts        # API 模块专用类型
└── components/
    └── Button/
        └── types.ts    # Button 组件专用类型
```

---

## 🚀 快速开始

### 1. 安装依赖

```bash
pnpm install
```

### 2. 启动开发服务器

```bash
pnpm dev
```

### 3. 构建生产版本

```bash
pnpm build
```

---

## 💡 使用示例

### 导入类型

```typescript
// 从全局类型导入
import type { User, ApiResponse, Pagination } from '@/types'

// 使用类型
const user: User = {
  id: 1,
  username: 'admin',
  email: 'admin@example.com',
  role: 'admin',
  createdAt: '2024-01-01',
  updatedAt: '2024-01-01',
}
```

### 使用 es-toolkit

```typescript
import { debounce, throttle, chunk, uniq } from 'es-toolkit'

// 防抖
const debouncedFn = debounce(() => console.log('debounced'), 300)

// 节流
const throttledFn = throttle(() => console.log('throttled'), 300)

// 数组分块
const chunks = chunk([1, 2, 3, 4, 5], 2) // [[1, 2], [3, 4], [5]]

// 数组去重
const unique = uniq([1, 2, 2, 3, 3, 4]) // [1, 2, 3, 4]
```

### 使用 Axios

```typescript
import axios from 'axios'
import type { ApiResponse, User } from '@/types'

// 创建 axios 实例
const api = axios.create({
  baseURL: '/api',
  timeout: 10000
})

// 发送请求
const getUser = async (id: number): Promise<User> => {
  const response = await api.get<ApiResponse<User>>(\`/users/\${id}\`)
  return response.data.data
}
```

### 使用 Vue Router

```typescript
import { useRouter, useRoute } from 'vue-router'

// 在组件中使用
const router = useRouter()
const route = useRoute()

// 编程式导航
router.push('/about')
router.push({ name: 'About' })

// 获取当前路由信息
console.log(route.path)
console.log(route.params)
```

---

## 📝 开发建议

### 1. 类型定义

- 优先使用 `interface` 定义对象类型
- 使用 `type` 定义联合类型、交叉类型等
- 为所有 API 响应定义类型
- 避免使用 `any`，使用 `unknown` 代替

### 2. 组件开发

- 使用 `<script setup lang="ts">` 语法
- 为 props 和 emits 定义类型
- 使用组合式 API（Composition API）

### 3. 代码风格

- 保存文件时会自动格式化
- 提交前运行 `pnpm format:check` 检查格式
- 遵循 Prettier 配置的代码风格

### 4. 路由管理

- 使用懒加载导入页面组件
- 为路由添加 meta 信息（标题、权限等）
- 使用路由守卫处理权限控制

### 5. 使用 Vite DevTools

- **热模块替换（HMR）** - 修改代码后自动更新，无需刷新页面
- **源码映射** - 在浏览器中调试时可以看到原始的 TypeScript 代码
- **性能分析** - 在开发模式下，Vite 会在控制台显示模块加载时间
- **依赖预构建** - Vite 自动预构建依赖，提升开发服务器启动速度
- **浏览器 DevTools** - 使用浏览器的开发者工具调试 Vue 组件
  - 安装 [Vue DevTools](https://devtools.vuejs.org/) 浏览器扩展获得更好的调试体验

---

## 🔧 配置文件说明

### `tsconfig.json`

TypeScript 主配置文件，继承自 `@vue/tsconfig`

### `tsconfig.app.json`

应用代码的 TypeScript 配置：

- 包含 `src/**/*.ts`、`src/**/*.vue` 等文件
- 启用严格的类型检查
- 配置 Vite 客户端类型

### `vite.config.ts`

Vite 构建配置：

- Vue 插件配置
- Tailwind CSS 集成
- 路径别名配置

### `.prettierrc`

Prettier 格式化规则配置

### `.prettierignore`

Prettier 忽略的文件和目录

---

## 📚 相关文档

- [Vue 3 官方文档](https://cn.vuejs.org/)
- [TypeScript 官方文档](https://www.typescriptlang.org/)
- [Vite 官方文档](https://cn.vitejs.dev/)
- [Ant Design Vue Next 文档](https://antdv-next.com/)
- [Tailwind CSS 文档](https://tailwindcss.com/)
- [Vue Router 文档](https://router.vuejs.org/zh/)
- [Axios 文档](https://axios-http.com/)
- [es-toolkit 文档](https://es-toolkit.slash.page/)
- [Prettier 文档](https://prettier.io/)
- [Vue DevTools](https://devtools.vuejs.org/) - Vue 官方浏览器调试工具

---

## ✨ 项目特点

1. **现代化技术栈** - 使用最新的 Vue 3、TypeScript 和 Vite
2. **类型安全** - 完整的 TypeScript 类型定义
3. **代码规范** - 统一的代码格式化配置
4. **组件化开发** - 基于 Ant Design Vue Next 的组件库
5. **工具类丰富** - 集成 es-toolkit 提供常用工具函数
6. **开发体验优秀** - Vite 内置 DevTools，支持热更新、源码映射、性能分析
7. **调试友好** - 配合 Vue DevTools 浏览器扩展，提供完整的调试体验

---

**最后更新**: 2026-05-08
