import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { AdminService, AdminUser, Role } from '../../services/admin.service';

@Component({
  selector: 'app-admin-users',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './admin-users.component.html',
  styleUrl: './admin-users.component.scss'
})
export class AdminUsersComponent implements OnInit {
  private adminService = inject(AdminService);

  users: AdminUser[] = [];
  roles: Role[] = [];
  loading = false;
  page = 1;
  pageSize = 20;
  totalPages = 0;
  totalCount = 0;

  
  showBanModal = false;
  showRoleModal = false;
  selectedUser: AdminUser | null = null;
  banReason = '';
  selectedRole = '';

  ngOnInit(): void {
    this.loadUsers();
    this.loadRoles();
  }

  loadUsers(): void {
    this.loading = true;
    this.adminService.getUsers(this.page, this.pageSize).subscribe({
      next: (result) => {
        this.users = result.items;
        this.totalPages = result.totalPages;
        this.totalCount = result.totalCount;
        this.loading = false;
      },
      error: () => {
        this.loading = false;
      }
    });
  }

  loadRoles(): void {
    this.adminService.getRoles().subscribe({
      next: (roles) => {
        this.roles = roles;
      }
    });
  }

  openBanModal(user: AdminUser): void {
    this.selectedUser = user;
    this.banReason = user.banReason || '';
    this.showBanModal = true;
  }

  closeBanModal(): void {
    this.showBanModal = false;
    this.selectedUser = null;
    this.banReason = '';
  }

  toggleBan(): void {
    if (!this.selectedUser) return;
    
    const newBanStatus = !this.selectedUser.isBanned;
    this.adminService.banUser(this.selectedUser.id, newBanStatus, this.banReason).subscribe({
      next: () => {
        this.loadUsers();
        this.closeBanModal();
      }
    });
  }

  openRoleModal(user: AdminUser): void {
    this.selectedUser = user;
    this.selectedRole = user.role;
    this.showRoleModal = true;
  }

  closeRoleModal(): void {
    this.showRoleModal = false;
    this.selectedUser = null;
    this.selectedRole = '';
  }

  changeRole(): void {
    if (!this.selectedUser || !this.selectedRole) return;
    
    this.adminService.setUserRole(this.selectedUser.id, this.selectedRole).subscribe({
      next: () => {
        this.loadUsers();
        this.closeRoleModal();
      }
    });
  }

  prevPage(): void {
    if (this.page > 1) {
      this.page--;
      this.loadUsers();
    }
  }

  nextPage(): void {
    if (this.page < this.totalPages) {
      this.page++;
      this.loadUsers();
    }
  }

  formatDate(date: string): string {
    return new Date(date).toLocaleString('ru-RU');
  }
}
