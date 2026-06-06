import { Component, OnInit, inject, signal } from '@angular/core';
import { CardModule } from 'primeng/card';
import { MessageModule } from 'primeng/message';
import { ProgressSpinnerModule } from 'primeng/progressspinner';
import { TableModule } from 'primeng/table';

import { TeacherCourse } from '../../../core/teacher/teacher.models';
import { TeacherService } from '../../../core/teacher/teacher.service';

@Component({
  selector: 'app-teacher-courses-page',
  imports: [CardModule, MessageModule, ProgressSpinnerModule, TableModule],
  templateUrl: './teacher-courses.page.html',
  styleUrl: './teacher-courses.page.css',
})
export class TeacherCoursesPage implements OnInit {
  private readonly teacherService = inject(TeacherService);

  readonly courses = signal<TeacherCourse[]>([]);
  readonly loading = signal(true);
  readonly errorMessage = signal<string | null>(null);

  ngOnInit(): void {
    this.loadCourses();
  }

  loadCourses(): void {
    this.loading.set(true);
    this.errorMessage.set(null);

    this.teacherService.getCourses().subscribe({
      next: (courses) => this.courses.set(courses),
      error: () => {
        this.errorMessage.set('Dersleriniz yüklenemedi.');
        this.loading.set(false);
      },
      complete: () => this.loading.set(false),
    });
  }
}
