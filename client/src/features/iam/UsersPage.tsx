import { Lock, Plus, Search, Unlock } from 'lucide-react'
import { useMemo, useState } from 'react'
import { useAuth } from '../../app/useAuth'
import { extractApiErrorMessage } from '../../shared/api/problemDetails'
import {
  Alert,
  Badge,
  Button,
  Card,
  CardContent,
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

  const usersQuery = useUsersQuery()
  const updateStatusMutation = useUpdateUserStatusMutation()

  const allUsers = useMemo(() => usersQuery.data ?? [], [usersQuery.data])

  const stats = useMemo(() => {
    let active = 0
    let withLicense = 0
    for (const u of allUsers) {
      if (u.isActive) active += 1
      if (u.practitionerCode) withLicense += 1
    }
    return { total: allUsers.length, active, withLicense }
  }, [allUsers])

  const displayedUsers = useMemo(() => {
    const kw = search.trim().toLowerCase()
    return allUsers.filter((u) => {
      if (roleFilter && !u.roles.includes(roleFilter)) {
        return false
      }
      if (statusFilter === 'active' && !u.isActive) {
        return false
      }
      if (statusFilter === 'inactive' && u.isActive) {
        return false
      }
      if (!kw) {
        return true
      }
      return (
        u.username.toLowerCase().includes(kw) ||
        u.fullName.toLowerCase().includes(kw) ||
        (u.email?.toLowerCase().includes(kw) ?? false) ||
        (u.practitionerCode?.toLowerCase().includes(kw) ?? false)
      )
    })
  }, [allUsers, roleFilter, statusFilter, search])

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
    <div className="space-y-4">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <span className="text-[11px] font-semibold tracking-wider text-slate-500 uppercase">
            QUẢN TRỊ HỆ THỐNG
          </span>
          <h1 className="mt-1 text-xl font-bold tracking-tight text-slate-900">
            Quản lý Tài khoản Người dùng
          </h1>
          <p className="mt-0.5 text-xs text-slate-500">
            Phân quyền Lớp 1 (9 vai trò RBAC) và kiểm soát trạng thái kích hoạt tài khoản nội bộ.
          </p>
        </div>
        <Button
          variant="primary"
          size="sm"
          leftIcon={<Plus className="h-3.5 w-3.5" />}
          onClick={() => setIsCreateOpen(true)}
        >
          Tạo tài khoản mới
        </Button>
      </div>

      {/* Unified Summary Strip */}
      <div className="grid grid-cols-1 divide-y divide-slate-200 rounded-md border border-[#E2E8F0] bg-white sm:grid-cols-3 sm:divide-x sm:divide-y-0">
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Tổng số tài khoản</p>
          <p className="mt-1 text-[15px] font-semibold text-slate-900 tabular-nums">
            {stats.total} tài khoản
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Đang hoạt động</p>
          <p className="mt-1 text-[15px] font-semibold text-emerald-700 tabular-nums">
            {stats.active}
          </p>
        </div>
        <div className="px-4 py-3">
          <p className="text-xs text-slate-500">Gắn hồ sơ GPHN (Lớp 2)</p>
          <p className="mt-1 text-[15px] font-semibold text-slate-900 tabular-nums">
            {stats.withLicense} nhân sự hành nghề
          </p>
        </div>
      </div>

      <Card>
        <div className="flex flex-wrap items-center justify-between gap-2 border-b border-[#E2E8F0] px-4 py-3">
          <h2 className="text-[15px] font-bold tracking-tight text-slate-900">
            Danh sách tài khoản hệ thống
          </h2>
          <span className="font-mono text-[11.5px] text-slate-400">
            RBAC · ARGON2ID
          </span>
        </div>

        <div className="flex flex-wrap items-center justify-between gap-2.5 border-b border-[#E2E8F0] bg-white px-4 py-2.5">
          <div className="flex flex-1 flex-wrap items-center gap-2.5">
            <div className="w-full sm:w-68">
              <Input
                placeholder="Tìm tên đăng nhập, họ tên, email..."
                value={search}
                onChange={(e) => setSearch(e.target.value)}
                leftElement={<Search className="h-3.5 w-3.5" />}
              />
            </div>
            <div className="w-full sm:w-52">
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
            <div className="w-full sm:w-44">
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

          <span className="font-mono text-xs text-slate-500 tabular-nums">
            {displayedUsers.length} tài khoản
          </span>
        </div>

        <CardContent className="p-0">
          {usersQuery.isLoading ? (
            <div className="p-6">
              <PageLoader message="Đang tải danh sách tài khoản..." />
            </div>
          ) : usersQuery.isError ? (
            <div className="p-4">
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
                  <TableHead className="w-12">TT</TableHead>
                  <TableHead>TÀI KHOẢN &amp; HỌ TÊN</TableHead>
                  <TableHead>VAI TRÒ RBAC</TableHead>
                  <TableHead className="w-32">MÃ NHÂN SỰ</TableHead>
                  <TableHead className="w-40">NGÀY TẠO</TableHead>
                  <TableHead>TRẠNG THÁI</TableHead>
                  <TableHead className="text-right">THAO TÁC</TableHead>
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
                  displayedUsers.map((account, idx) => {
                    const isSelf = account.id === currentUser?.id
                    const roleText = account.roles.map((r) => getRoleLabel(r)).join(' · ')
                    const roleCodes = account.roles.join(' · ')

                    return (
                      <TableRow key={account.id}>
                        <TableCell className="font-mono text-xs text-slate-400 tabular-nums">
                          {String(idx + 1).padStart(2, '0')}
                        </TableCell>
                        <TableCell>
                          <p className="font-mono text-xs font-medium text-slate-900">
                            {account.username}
                            {isSelf && (
                              <span className="ml-1.5 font-sans text-[11px] font-medium text-[#0F766E]">
                                · Phiên của bạn
                              </span>
                            )}
                          </p>
                          <p className="line-clamp-1 text-[13px] text-slate-700">
                            {account.fullName}
                            {account.email ? (
                              <span className="text-slate-400"> · {account.email}</span>
                            ) : null}
                          </p>
                        </TableCell>
                        <TableCell className="max-w-xs">
                          <p className="line-clamp-1 text-[13px] text-slate-800" title={roleText}>
                            {roleText}
                          </p>
                          <p className="line-clamp-1 font-mono text-[11px] text-slate-400">
                            {roleCodes}
                          </p>
                        </TableCell>
                        <TableCell className="font-mono text-xs text-slate-700">
                          {account.practitionerCode ?? (
                            <span className="font-sans text-slate-400">—</span>
                          )}
                        </TableCell>
                        <TableCell className="font-mono text-xs text-slate-500 tabular-nums">
                          {formatDateTime(account.createdAt)}
                        </TableCell>
                        <TableCell>
                          <Badge variant={account.isActive ? 'active' : 'retired'} withDot>
                            {account.isActive ? 'Đang hoạt động' : 'Đã khóa'}
                          </Badge>
                        </TableCell>
                        <TableCell className="text-right whitespace-nowrap">
                          {isSelf ? (
                            <span
                              title="Hệ thống chặn tự khóa tài khoản đang đăng nhập để bảo vệ quyền quản trị."
                              className="font-mono text-[11.5px] text-slate-400"
                            >
                              Đang đăng nhập
                            </span>
                          ) : (
                            <Button
                              variant={account.isActive ? 'outline' : 'secondary'}
                              size="xs"
                              leftIcon={
                                account.isActive ? (
                                  <Lock className="h-3.5 w-3.5 text-red-600" />
                                ) : (
                                  <Unlock className="h-3.5 w-3.5 text-[#0F766E]" />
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

        <div className="flex items-center justify-between rounded-b-md border-t border-[#E2E8F0] bg-[#FAFBFC] px-4 py-2.5 text-xs text-slate-500">
          <span className="tabular-nums">
            Hiển thị <strong className="font-semibold text-slate-700">{displayedUsers.length}</strong>{' '}
            / <strong className="font-semibold text-slate-700">{stats.total}</strong> tài khoản
          </span>
          <span className="font-mono text-[11.5px] text-slate-400">
            IAM.USER_ACCOUNTS
          </span>
        </div>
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
