import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { CardModule } from 'primeng/card';
import { MessageModule } from 'primeng/message';
import { ProgressSpinnerModule } from 'primeng/progressspinner';
import { SelectModule } from 'primeng/select';
import { TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';

import { Course, CourseAssignmentUser, ManagerUser } from '../../../core/manager/manager.models';
import { ManagerService } from '../../../core/manager/manager.service';

@Component({
  selector: 'app-manager-course-assignments-page',
  imports: [
    FormsModule,
    ButtonModule,
    CardModule,
    DatePipe,
    MessageModule,
    ProgressSpinnerModule,
    SelectModule,
    TableModule,
    TagModule,
  ],
  templateUrl: './manager-course-assignments.page.html',
  styleUrl: './manager-course-assignments.page.css',
})
export class ManagerCourseAssignmentsPage implements OnInit {
  private readonly managerService = inject(ManagerService);

  readonly courses = signal<Course[]>([]);
  readonly teachers = signal<ManagerUser[]>([]);
  readonly students = signal<ManagerUser[]>([]);
  readonly assignedTeachers = signal<CourseAssignmentUser[]>([]);
  readonly assignedStudents = signal<CourseAssignmentUser[]>([]);

  readonly selectedCourseId = signal<string | null>(null);
  readonly selectedTeacherId = signal<string | null>(null);
  readonly selectedStudentId = signal<string | null>(null);

  readonly initialLoading = signal(true);
  readonly assignmentsLoading = signal(false);
  readonly assigningTeacher = signal(false);
  readonly assigningStudent = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly successMessage = signal<string | null>(null);

  readonly activeCourses = computed(() => this.courses().filter((course) => course.isActive));
  readonly activeTeachers = computed(() => this.teachers().filter((teacher) => teacher.isActive));
  readonly activeStudents = computed(() => this.students().filter((student) => student.isActive));
  readonly selectedCourse = computed(() =>
    this.courses().find((course) => course.id === this.selectedCourseId()) ?? null,
  );

  ngOnInit(): void {
    this.loadInitialData();
  }

  loadInitialData(): void {
    this.initialLoading.set(true);
    this.errorMessage.set(null);

    let completed = 0;
    const markComplete = () => {
      completed += 1;
      if (completed === 3) {
        this.initialLoading.set(false);
      }
    };

    this.managerService.getCourses().subscribe({
      next: (courses) => this.courses.set(courses),
      error: () => {
        this.errorMessage.set('Ders listesi yüklenemedi.');
        markComplete();
      },
      complete: markComplete,
    });

    this.managerService.getTeachers().subscribe({
      next: (teachers) => this.teachers.set(teachers),
      error: () => {
        this.errorMessage.set('Öğretmen listesi yüklenemedi.');
        markComplete();
      },
      complete: markComplete,
    });

    this.managerService.getStudents().subscribe({
      next: (students) => this.students.set(students),
      error: () => {
        this.errorMessage.set('Öğrenci listesi yüklenemedi.');
        markComplete();
      },
      complete: markComplete,
    });
  }

  onCourseChange(courseId: string | null): void {
    this.selectedCourseId.set(courseId);
    this.selectedTeacherId.set(null);
    this.selectedStudentId.set(null);
    this.successMessage.set(null);
    this.errorMessage.set(null);
    this.assignedTeachers.set([]);
    this.assignedStudents.set([]);

    if (courseId) {
      this.loadAssignments(courseId);
    }
  }

  loadAssignments(courseId = this.selectedCourseId()): void {
    if (!courseId) {
      return;
    }

    this.assignmentsLoading.set(true);
    this.errorMessage.set(null);

    let completed = 0;
    const markComplete = () => {
      completed += 1;
      if (completed === 2) {
        this.assignmentsLoading.set(false);
      }
    };

    this.managerService.getCourseTeachers(courseId).subscribe({
      next: (teachers) => this.assignedTeachers.set(teachers),
      error: () => {
        this.errorMessage.set('Atanmış öğretmenler yüklenemedi.');
        markComplete();
      },
      complete: markComplete,
    });

    this.managerService.getCourseStudents(courseId).subscribe({
      next: (students) => this.assignedStudents.set(students),
      error: () => {
        this.errorMessage.set('Atanmış öğrenciler yüklenemedi.');
        markComplete();
      },
      complete: markComplete,
    });
  }

  assignTeacher(): void {
    const courseId = this.selectedCourseId();
    const teacherId = this.selectedTeacherId();
    if (!courseId || !teacherId || this.assigningTeacher()) {
      return;
    }

    this.assigningTeacher.set(true);
    this.errorMessage.set(null);
    this.successMessage.set(null);

    this.managerService.assignTeacher(courseId, { userId: teacherId }).subscribe({
      next: () => {
        this.selectedTeacherId.set(null);
        this.successMessage.set('Öğretmen derse atandı.');
        this.loadAssignments(courseId);
      },
      error: (error) => {
        this.errorMessage.set(error?.error?.message ?? 'Öğretmen atanamadı.');
        this.assigningTeacher.set(false);
      },
      complete: () => this.assigningTeacher.set(false),
    });
  }

  assignStudent(): void {
    const courseId = this.selectedCourseId();
    const studentId = this.selectedStudentId();
    if (!courseId || !studentId || this.assigningStudent()) {
      return;
    }

    this.assigningStudent.set(true);
    this.errorMessage.set(null);
    this.successMessage.set(null);

    this.managerService.assignStudent(courseId, { userId: studentId }).subscribe({
      next: () => {
        this.selectedStudentId.set(null);
        this.successMessage.set('Öğrenci derse atandı.');
        this.loadAssignments(courseId);
      },
      error: (error) => {
        this.errorMessage.set(error?.error?.message ?? 'Öğrenci atanamadı.');
        this.assigningStudent.set(false);
      },
      complete: () => this.assigningStudent.set(false),
    });
  }
}
