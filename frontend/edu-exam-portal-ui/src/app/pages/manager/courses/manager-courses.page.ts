import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { CardModule } from 'primeng/card';
import { InputTextModule } from 'primeng/inputtext';
import { MessageModule } from 'primeng/message';
import { ProgressSpinnerModule } from 'primeng/progressspinner';
import { TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { TextareaModule } from 'primeng/textarea';

import { Course } from '../../../core/manager/manager.models';
import { ManagerService } from '../../../core/manager/manager.service';

@Component({
  selector: 'app-manager-courses-page',
  imports: [
    ReactiveFormsModule,
    ButtonModule,
    CardModule,
    DatePipe,
    InputTextModule,
    MessageModule,
    ProgressSpinnerModule,
    TableModule,
    TagModule,
    TextareaModule,
  ],
  templateUrl: './manager-courses.page.html',
  styleUrl: './manager-courses.page.css',
})
export class ManagerCoursesPage implements OnInit {
  private readonly formBuilder = inject(FormBuilder);
  private readonly managerService = inject(ManagerService);

  readonly courses = signal<Course[]>([]);
  readonly loading = signal(true);
  readonly saving = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly successMessage = signal<string | null>(null);

  readonly form = this.formBuilder.nonNullable.group({
    name: ['', [Validators.required, Validators.minLength(2)]],
    code: ['', [Validators.required, Validators.minLength(2)]],
    description: ['', [Validators.maxLength(500)]],
  });

  ngOnInit(): void {
    this.loadCourses();
  }

  loadCourses(): void {
    this.loading.set(true);
    this.errorMessage.set(null);
    this.successMessage.set(null);

    this.managerService.getCourses().subscribe({
      next: (courses) => this.courses.set(courses),
      error: () => {
        this.errorMessage.set('Ders listesi yüklenemedi.');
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

    const value = this.form.getRawValue();
    this.saving.set(true);
    this.errorMessage.set(null);
    this.successMessage.set(null);

    this.managerService.createCourse({ ...value, code: value.code.toUpperCase() }).subscribe({
      next: () => {
        this.form.reset();
        this.successMessage.set('Ders başarıyla oluşturuldu.');
        this.loadCourses();
      },
      error: (error) => {
        this.errorMessage.set(error?.error?.message ?? 'Ders oluşturulamadı.');
        this.saving.set(false);
      },
      complete: () => this.saving.set(false),
    });
  }
}
