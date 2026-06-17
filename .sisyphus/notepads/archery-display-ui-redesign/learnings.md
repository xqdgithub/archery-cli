# Task 4 学习记录

## AntDesign Blazor Tabs API 要点

### TabPane 子内容结构
- `TabPane` 接受三个子内容区域：`TabTemplate`、`ChildContent`、`TabContextMenu`
- 自定义 Tab 标题使用 `<TabTemplate>` 而非 `<Tab>`
- 示例：
  ```razor
  <AntDesign.TabPane Key="xxx" Closable="true">
      <TabTemplate>
          @GetTabTitle(session)
      </TabTemplate>
      <ChildContent>
          <!-- 内容 -->
      </ChildContent>
  </AntDesign.TabPane>
  ```

### OnEdit 回调签名
- `OnEdit` 类型是 `Func<string, string, Task<bool>>`，不是 `EventCallback`
- 参数：`(key, action)`，action 为 "remove" 或 "add"
- 必须返回 `bool`，返回 `true` 表示操作成功
- 示例：
  ```csharp
  private async Task<bool> OnTabEdit(string key, string action)
  {
      if (action == "remove")
      {
          // 删除逻辑
          return true;
      }
      return false;
  }
  ```

### TabType 枚举
- 使用 `AntDesign.TabType.EditableCard`，不是 `TabsType`
- 完整路径：`@AntDesign.TabType.EditableCard`

## HttpClient 注册

### Blazor Server 中注册 HttpClient
- `AddHttpClient()` 注册的是 `IHttpClientFactory`，不是 `HttpClient` 实例
- 直接注入 `HttpClient` 需要手动注册：
  ```csharp
  builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri($"http://localhost:{port}") });
  ```
- 必须设置 `BaseAddress`，否则相对路径 API 调用会失败

## 布局设计

### 全屏布局结构
```
app-layout (100vh, flex column)
├── NavMenu (固定高度工具栏)
└── app-content (flex: 1, overflow: hidden)
    └── home-layout (height: 100%, flex column)
        ├── empty-state (居中显示)
        └── tabs-container (flex: 1, flex column)
            └── AntDesign.Tabs (flex: 1, flex column)
                ├── tabs-nav (Tab 栏)
                └── tabs-content-holder (flex: 1, overflow: auto)
                    └── tab-content (padding, overflow: auto)
```

### CSS 变量使用
- 所有颜色、间距、字体大小都使用 CSS 变量
- 示例：`var(--color-primary)`、`var(--spacing-md)`、`var(--font-size-sm)`
- 避免硬编码值，保持设计系统一致性

## 编译警告

### CS1668 LIB 环境变量警告
- 这是环境配置问题，非代码问题
- 不影响编译和运行
- 可以忽略
## Task 10 学习记录

### Razor 中中文属性值
- AntDesign Blazor 组件的中文属性值需要用 @() 包裹，否则 Razor 编译器会将中文字符当作 C# 表达式
- 示例：Description=@("暂无数据") 而非 Description="暂无数据"
- 纯英文属性值可以直接用双引号：Description="No data"

### 响应式布局断点
- 移动端 (<768px)：隐藏侧边栏，网格改为2列，简化导航栏
- 平板 (768-1024px)：侧边栏缩窄为200px，可折叠
- 桌面 (>1024px)：完整布局

### 表格样式优化
- ::deep .ant-table-cell 添加 padding: 8px 12px !important 和 line-height: 1.4
- ::deep .ant-table-thead > tr > th 添加 ont-weight: var(--font-weight-semibold) 和 ackground-color: var(--color-bg-tertiary)
- 行 hover 效果：::deep .ant-table-tbody > tr:hover > td 添加 ackground-color: var(--color-bg-secondary) !important 和 	ransition

### 英文文本中文化
- QueryInfoPanel 中 Instance→实例, DB→数据库, Schema→模式, Table→表
- AntDesign.Empty 默认显示"No Data"，需设置 Description=@("暂无数据")
