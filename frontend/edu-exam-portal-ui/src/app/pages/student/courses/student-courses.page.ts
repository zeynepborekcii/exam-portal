import { DatePipe } from '@angular/common';
import { Component, OnInit, inject, signal } from '@angular/core';
import { CardModule } from 'primeng/card';
import { MessageModule } from 'primeng/message';
import { ProgressSpinnerModule } from 'primeng/progressspinner';
import { TableModule } from 'primeng/table';

import { StudentCourse } from '../../../core/student/student.models';
import { StudentService } from '../../../core/student/student.service';

@Component({
  selector: 'app-student-courses-page',
  imports: [DatePipe, CardModule, MessageModule, ProgressSpinnerModule, TableModule],
  templateUrl: './student-courses.page.html',
  styleUrl: './student-courses.page.css',
})
export class StudentCoursesPage implements OnInit {
  private readonly studentService = inject(StudentService);

  readonly courses = signal<StudentCourse[]>([]);
  readonly loading = signal(true);
  readonly errorMessage = signal<string | null>(null);

  ngOnInit(): void {
    this.loadCourses();
  }

  loadCourses(): void {
    this.loading.set(true);
    this.errorMessage.set(null);

    this.studentService.getCourses().subscribe({
      next: (courses) => this.courses.set(courses),
      error: () => {
        this.errorMessage.set('Dersleriniz yüklenemedi.');
        this.loading.set(false);
      },
      complete: () => this.loading.set(false),
    });
  }
}
