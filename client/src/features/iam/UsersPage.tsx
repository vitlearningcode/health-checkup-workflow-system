import { Lock, Plus, Search, ShieldCheck, Unlock, UserCheck } from 'lucide-react'
import { useMemo, useState } from 'react'
import { useAuth } from '../../app/useAuth'
import { extractApiErrorMessage } from '../../shared/api/problemDetails'
import {
  Alert,
  Badge,
  Button,
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
  ConfirmDialog,
  EmptyTableState,
  Input,
  PageLoader,
  Select,
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
  useToast,
} from '../../shared/components/ui'
import { KSK_ROLES, ROLE_LABELS, getRoleLabel } from '../../shared/constants/domain'
import { formatDateTime } from '../../shared/utils/format'
import { CreateUserModal } from './components/CreateUserModal'
import { useUpdateUserStatusMutation, useUsersQuery } from './hooks'
import type { UserAccountDto } from './types'

export function UsersPage() {
  const { user: currentUser } = useAuth()
  const toast = useToast()

  const [search, setSearch] = useState('')
  const [roleFilter, setRoleFilter] = useState('')
  const [statusFilter, setStatusFilter] = useState<'all' | 'active' | 'inactive'>('all')
  const [isCreateOpen, setIsCreateOpen] = useState(false)
  const [pendingToggleUser, setPendingToggleUser] = useState<UserAccountDto | null>(null)

  const queryParams = useMemo(
    () => ({
      role: roleFilter || undefined,
      activeOnly: statusFilter === 'active' ? true : undefined,
      search: search.trim() || undefined,
    }),
    [roleFilter, statusFilter, search],
  )

  const usersQuery = useUsersQuery(queryParams)
  const updateStatusMutation = useUpdateUserStatusMutation()

  const displayedUsers = useMemo(() => {
    const list = usersQuery.data ?? []
    if (statusFilter === 'inactive') {
      return list.filter((u) => !u.isActive)
    }
    return list
  }, [usersQuery.data, statusFilter])

  const handleConfirmToggleStatus = async () => {
    if (!pendingToggleUser) {
      return
    }
    const nextStatus = !pendingToggleUser.isActive
    try {
      await updateStatusMutation.mutateAsync({
        id: pendingToggleUser.id,
        payload: { isActive: nextStatus },
      })
      toast.success(
        nextStatus
          ? `Đã mở khóa tài khoản "${pendingToggleUser.username}".`
          : `Đã khóa tài khoản "${pendingToggleUser.username}".`,
      )
      setPendingToggleUser(null)
    } catch (err: unknown) {
      toast.error(extractApiErrorMessage(err, 'Không thể cập nhật trạng thái tài khoản.'))
    }
  }

  return (
    <div className="space-y-5">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h1 className="text-lg font-bold text-slate-900">Quản lý Tài khoản Người dùng</h1>
          <p className="text-xs text-slate-500">
            Phân quyền Lớp 1 (9 vai trò RBAC) và quản lý trạng thái kích hoạt tài khoản nội bộ.
          </p>
        </div>
        <Button
          variant="primary"
          leftIcon={<Plus className="h-4 w-4" />}
          onClick={() => setIsCreateOpen(true)}
        >
          Tạo tài khoản mới
        </Button>
      </div>

      <Card>
        <CardHeader className="bg-slate-50/50">
          <div>
            <CardTitle>Danh sách tài khoản hệ thống</CardTitle>
            <CardDescription>
              Tổng số hiển thị: {displayedUsers.length} tài khoản
            </CardDescription>
          </div>

          <div className="flex w-full flex-col gap-2.5 sm:w-auto sm:flex-row sm:items-center">
            <div className="w-full sm:w-64">
              <Input
                placeholder="Tìm tên đăng nhập, họ tên, email..."
                value={search}
                onChange={(e) => setSearch(e.target.value)}
                leftElement={<Search className="h-4 w-4" />}
              />
            </div>
            <div className="w-full sm:w-48">
              <Select
                aria-label="Lọc theo vai trò"
                value={roleFilter}
                onChange={(e) => setRoleFilter(e.target.value)}
                options={[
                  { value: '', label: 'Tất cả vai trò' },
                  ...KSK_ROLES.map((r) => ({ value: r, label: ROLE_LABELS[r] })),
                ]}
              />
            </div>
            <div className="w-full sm:w-40">
              <Select
                aria-label="Lọc theo trạng thái"
                value={statusFilter}
                onChange={(e) =>
                  setStatusFilter(e.target.value as 'all' | 'active' | 'inactive')
                }
                options={[
                  { value: 'all', label: 'Mọi trạng thái' },
                  { value: 'active', label: 'Đang hoạt động' },
                  { value: 'inactive', label: 'Đã khóa' },
                ]}
              />
            </div>
          </div>
        </CardHeader>

        <CardContent className="p-0">
          {usersQuery.isLoading ? (
            <div className="p-6">
              <PageLoader message="Đang tải danh sách tài khoản..." />
            </div>
          ) : usersQuery.isError ? (
            <div className="p-5">
              <Alert
                variant="error"
                title="Không tải được danh sách tài khoản"
                action={
                  <Button
                    variant="outline"
                    size="xs"
                    onClick={() => void usersQuery.refetch()}
                  >
                    Thử tải lại
                  </Button>
                }
              >
                {extractApiErrorMessage(usersQuery.error)}
              </Alert>
            </div>
          ) : (
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead>Tài khoản</TableHead>
                  <TableHead>Họ và tên / Email</TableHead>
                  <TableHead>Vai trò RBAC</TableHead>
                  <TableHead>Nhân sự gắn kết</TableHead>
                  <TableHead>Ngày tạo</TableHead>
                  <TableHead>Trạng thái</TableHead>
                  <TableHead className="text-right">Thao tác</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {displayedUsers.length === 0 ? (
                  <EmptyTableState
                    colSpan={7}
                    title="Không tìm thấy tài khoản nào"
                    description="Hãy thử đổi bộ lọc vai trò, trạng thái hoặc từ khóa tìm kiếm."
                  />
                ) : (
                  displayedUsers.map((account) => {
                    const isSelf = account.id === currentUser?.id
                    return (
                      <TableRow key={account.id}>
                        <TableCell>
                          <div className="flex items-center gap-1.5">
                            <span className="font-mono text-xs font-semibold text-slate-900">
                              {account.username}
                            </span>
                            {isSelf && <Badge variant="teal">Bạn</Badge>}
                          </div>
                        </TableCell>
                        <TableCell>
                          <p className="font-medium text-slate-900">{account.fullName}</p>
                          <p className="text-xs text-slate-500">{account.email ?? '—'}</p>
                        </TableCell>
                        <TableCell>
                          <div className="flex max-w-xs flex-wrap gap-1">
                            {account.roles.map((r) => (
                              <Badge
                                key={r}
                                variant={r === 'ADMIN' ? 'purple' : 'info'}
                              >
                                <ShieldCheck className="h-3 w-3" />
                                {getRoleLabel(r)}
                              </Badge>
                            ))}
                          </div>
                        </TableCell>
                        <TableCell>
                          {account.practitionerCode ? (
                            <Badge variant="teal">
                              <UserCheck className="h-3 w-3" />
                              {account.practitionerCode}
                            </Badge>
                          ) : (
                            <span className="text-xs text-slate-400">Chưa gắn GPHN</span>
                          )}
                        </TableCell>
                        <TableCell className="text-xs text-slate-600">
                          {formatDateTime(account.createdAt)}
                        </TableCell>
                        <TableCell>
                          <Badge variant={account.isActive ? 'active' : 'retired'}>
                            {account.isActive ? 'Đang hoạt động' : 'Đã khóa'}
                          </Badge>
                        </TableCell>
                        <TableCell className="text-right">
                          {isSelf ? (
                            <span
                              title="Hệ thống chặn tự khóa tài khoản đang đăng nhập để bảo vệ quyền quản trị."
                              className="inline-flex items-center gap-1 rounded-md border border-slate-200 bg-slate-50 px-2.5 py-1 text-xs text-slate-400"
                            >
                              Đang đăng nhập
                            </span>
                          ) : (
                            <Button
                              variant={account.isActive ? 'outline' : 'secondary'}
                              size="xs"
                              leftIcon={
                                account.isActive ? (
                                  <Lock className="h-3.5 w-3.5 text-rose-600" />
                                ) : (
                                  <Unlock className="h-3.5 w-3.5 text-teal-700" />
                                )
                              }
                              onClick={() => setPendingToggleUser(account)}
                            >
                              {account.isActive ? 'Khóa TK' : 'Mở khóa'}
                            </Button>
                          )}
                        </TableCell>
                      </TableRow>
                    )
                  })
                )}
              </TableBody>
            </Table>
          )}
        </CardContent>
      </Card>

      <CreateUserModal
        isOpen={isCreateOpen}
        onClose={() => setIsCreateOpen(false)}
      />

      <ConfirmDialog
        isOpen={Boolean(pendingToggleUser)}
        onClose={() => setPendingToggleUser(null)}
        onConfirm={handleConfirmToggleStatus}
        isLoading={updateStatusMutation.isPending}
        title={
          pendingToggleUser?.isActive
            ? 'Xác nhận khóa tài khoản người dùng'
            : 'Xác nhận mở khóa tài khoản'
        }
        confirmText={pendingToggleUser?.isActive ? 'Khóa tài khoản' : 'Mở khóa tài khoản'}
        confirmVariant={pendingToggleUser?.isActive ? 'danger' : 'primary'}
        message={
          pendingToggleUser ? (
            <span>
              Bạn có chắc chắn muốn{' '}
              <strong>{pendingToggleUser.isActive ? 'khóa' : 'kích hoạt lại'}</strong> tài khoản{' '}
              <span className="font-mono font-semibold">{pendingToggleUser.username}</span> (
              {pendingToggleUser.fullName})?
            </span>
          ) : null
        }
      />
    </div>
  )
}
