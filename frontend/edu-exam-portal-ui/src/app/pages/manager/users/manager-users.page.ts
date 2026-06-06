import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { CardModule } from 'primeng/card';
import { InputTextModule } from 'primeng/inputtext';
import { MessageModule } from 'primeng/message';
import { PasswordModule } from 'primeng/password';
import { ProgressSpinnerModule } from 'primeng/progressspinner';
import { TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';

import { ManagerUser } from '../../../core/manager/manager.models';
import { ManagerService } from '../../../core/manager/manager.service';

type UserPageMode = 'teachers' | 'students';

@Component({
  selector: 'app-manager-users-page',
  imports: [
    ReactiveFormsModule,
    ButtonModule,
    CardModule,
    DatePipe,
    InputTextModule,
    MessageModule,
    PasswordModule,
    ProgressSpinnerModule,
    TableModule,
    TagModule,
  ],
  templateUrl: './manager-users.page.html',
  styleUrl: './manager-users.page.css',
})
export class ManagerUsersPage implements OnInit {
  private readonly formBuilder = inject(FormBuilder);
  private readonly managerService = inject(ManagerService);
  private readonly route = inject(ActivatedRoute);

  readonly mode = signal<UserPageMode>('teachers');
  readonly users = signal<ManagerUser[]>([]);
  readonly loading = signal(true);
  readonly saving = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly successMessage = signal<string | null>(null);

  readonly title = computed(() => (this.mode() === 'teachers' ? 'Öğretmenler' : 'Öğrenciler'));
  readonly emptyText = computed(() =>
    this.mode() === 'teachers' ? 'Henüz öğretmen kaydı yok.' : 'Henüz öğrenci kaydı yok.',
  );

  readonly form = this.formBuilder.nonNullable.group({
    fullName: ['', [Validators.required, Validators.minLength(3)]],
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required, Validators.minLength(8)]],
  });

  ngOnInit(): void {
    this.route.data.subscribe((data) => {
      this.mode.set(data['mode'] as UserPageMode);
      this.form.reset();
      this.loadUsers();
    });
  }

  loadUsers(): void {
    this.loading.set(true);
    this.errorMessage.set(null);
    this.successMessage.set(null);

    const request = this.mode() === 'teachers'
      ? this.managerService.getTeachers()
      : this.managerService.getStudents();

    request.subscribe({
      next: (users) => this.users.set(users),
      error: () => {
        this.errorMessage.set('Liste yüklenemedi.');
        this.loading.set(false);
      },
      complete: () => this.loading.set(false),
    });
  }

  save(): void {
    if (this.form.invalid || this.saving()) {
      this.form.markAllAsTouched();
      return;
    }

    this.saving.set(true);
    this.errorMessage.set(null);
    this.successMessage.set(null);

    const request = this.mode() === 'teachers'
      ? this.managerService.createTeacher(this.form.getRawValue())
      : this.managerService.createStudent(this.form.getRawValue());

    request.subscribe({
      next: () => {
        this.form.reset();
        this.successMessage.set('Kayıt başarıyla oluşturuldu.');
        this.loadUsers();
      },
      error: (error) => {
        this.errorMessage.set(error?.error?.message ?? 'Kayıt oluşturulamadı.');
        this.saving.set(false);
      },
      complete: () => this.saving.set(false),
    });
  }
}
