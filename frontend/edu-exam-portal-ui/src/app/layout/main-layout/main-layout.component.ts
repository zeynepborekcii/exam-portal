import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { ButtonModule } from 'primeng/button';

import { AuthService } from '../../core/auth/auth.service';
import { UserRole } from '../../core/auth/auth.models';

interface SidebarItem {
  label: string;
  icon: string;
  route: string;
}

const menuByRole: Record<UserRole, SidebarItem[]> = {
  Manager: [
    { label: 'Panel', icon: 'pi pi-home', route: '/manager/dashboard' },
    { label: 'Öğretmenler', icon: 'pi pi-briefcase', route: '/manager/teachers' },
    { label: 'Öğrenciler', icon: 'pi pi-users', route: '/manager/students' },
    { label: 'Dersler', icon: 'pi pi-book', route: '/manager/courses' },
    { label: 'Ders Atamaları', icon: 'pi pi-sitemap', route: '/manager/course-assignments' },
    { label: 'Sınavlar', icon: 'pi pi-file-edit', route: '/manager/exams' },
    { label: 'Sonuçlar', icon: 'pi pi-chart-bar', route: '/manager/results' },
  ],
  Teacher: [
    { label: 'Panel', icon: 'pi pi-home', route: '/teacher/dashboard' },
    { label: 'Derslerim', icon: 'pi pi-book', route: '/teacher/courses' },
    { label: 'Soru Havuzu', icon: 'pi pi-database', route: '/teacher/question-bank' },
    { label: 'Sınavlar', icon: 'pi pi-file-edit', route: '/teacher/exams' },
    { label: 'Sınav Oluştur', icon: 'pi pi-plus-circle', route: '/teacher/create-exam' },
    { label: 'Sonuçlar', icon: 'pi pi-chart-bar', route: '/teacher/results' },
  ],
  Student: [
    { label: 'Panel', icon: 'pi pi-home', route: '/student/dashboard' },
    { label: 'Derslerim', icon: 'pi pi-book', route: '/student/courses' },
    { label: 'Sınavlarım', icon: 'pi pi-file-edit', route: '/student/exams' },
    { label: 'Sonuçlarım', icon: 'pi pi-chart-bar', route: '/student/results' },
  ],
};

@Component({
  selector: 'app-main-layout',
  imports: [RouterLink, RouterLinkActive, RouterOutlet, ButtonModule],
  templateUrl: './main-layout.component.html',
  styleUrl: './main-layout.component.css',
})
export class MainLayoutComponent {
  private readonly authService = inject(AuthService);

  readonly user = this.authService.user;
  readonly mobileMenuOpen = signal(false);
  readonly menuItems = computed(() => {
    const user = this.user();
    return user ? menuByRole[user.role] : [];
  });

  toggleMobileMenu(): void {
    this.mobileMenuOpen.update((isOpen) => !isOpen);
  }

  closeMobileMenu(): void {
    this.mobileMenuOpen.set(false);
  }

  logout(): void {
    this.closeMobileMenu();
    this.authService.logout();
  }
}
