import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { CardModule } from 'primeng/card';
import { InputTextModule } from 'primeng/inputtext';
import { MessageModule } from 'primeng/message';
import { ProgressSpinnerModule } from 'primeng/progressspinner';
import { SelectModule } from 'primeng/select';
import { TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { TextareaModule } from 'primeng/textarea';

import {
  GenerateExamFromPoolResponse,
  QuestionPoolSummary,
  QuestionSourceDifficulty,
  TeacherCourse,
} from '../../../core/teacher/teacher.models';
import { TeacherService } from '../../../core/teacher/teacher.service';

interface SourceDifficultyOption {
  label: string;
  value: QuestionSourceDifficulty;
}

@Component({
  selector: 'app-teacher-create-exam-page',
  imports: [
    FormsModule,
    ButtonModule,
    CardModule,
    InputTextModule,
    MessageModule,
    ProgressSpinnerModule,
    SelectModule,
    TableModule,
    TagModule,
    TextareaModule,
  ],
  templateUrl: './teacher-create-exam.page.html',
  styleUrl: './teacher-create-exam.page.css',
})
export class TeacherCreateExamPage implements OnInit {
  private readonly teacherService = inject(TeacherService);

  readonly courses = signal<TeacherCourse[]>([]);
  readonly summary = signal<QuestionPoolSummary>({ easyCount: 0, mediumCount: 0, hardCount: 0, totalCount: 0 });
  readonly generatedExam = signal<GenerateExamFromPoolResponse | null>(null);

  readonly selectedCourseId = signal<string | null>(null);
  readonly title = signal('');
  readonly description = signal('');
  readonly startDate = signal('');
  readonly endDate = signal('');
  readonly durationMinutes = signal(40);
  readonly questionSourceDifficulty = signal<QuestionSourceDifficulty | null>(null);
  readonly questionCount = signal(10);

  readonly initialLoading = signal(true);
  readonly summaryLoading = signal(false);
  readonly saving = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly successMessage = signal<string | null>(null);

  readonly sourceDifficultyOptions: SourceDifficultyOption[] = [
    { label: 'Kolay', value: 'Easy' },
    { label: 'Orta', value: 'Medium' },
    { label: 'Zor', value: 'Hard' },
    { label: 'Karma', value: 'Mixed' },
  ];

  readonly selectedCourse = computed(() =>
    this.courses().find((course) => course.id === this.selectedCourseId()) ?? null,
  );

  ngOnInit(): void {
    this.loadCourses();
  }

  loadCourses(): void {
    this.initialLoading.set(true);
    this.errorMessage.set(null);

    this.teacherService.getCourses().subscribe({
      next: (courses) => {
        this.courses.set(courses);
        if (courses.length > 0) {
          this.selectedCourseId.set(courses[0].id);
          this.loadSummary(courses[0].id);
        }
      },
      error: () => {
        this.errorMessage.set('Dersleriniz yüklenemedi.');
        this.initialLoading.set(false);
      },
      complete: () => this.initialLoading.set(false),
    });
  }

  onCourseChange(courseId: string | null): void {
    this.selectedCourseId.set(courseId);
    this.generatedExam.set(null);
    this.successMessage.set(null);
    this.errorMessage.set(null);
    this.summary.set({ easyCount: 0, mediumCount: 0, hardCount: 0, totalCount: 0 });

    if (courseId) {
      this.loadSummary(courseId);
    }
  }

  createExam(): void {
    const validationError = this.validateForm();
    this.errorMessage.set(null);
    this.successMessage.set(null);
    this.generatedExam.set(null);

    if (validationError) {
      this.errorMessage.set(validationError);
      return;
    }

    const courseId = this.selectedCourseId()!;
    const sourceDifficulty = this.questionSourceDifficulty()!;

    this.saving.set(true);
    this.teacherService
      .generateExamFromPool({
        courseId,
        title: this.title().trim(),
        description: this.description().trim(),
        startDate: this.formatLocalDateTime(this.startDate()),
        endDate: this.formatLocalDateTime(this.endDate()),
        durationMinutes: Number(this.durationMinutes()),
        questionSourceDifficulty: sourceDifficulty,
        questionCount: Number(this.questionCount()),
      })
      .subscribe({
        next: (exam) => {
          this.generatedExam.set(exam);
          this.successMessage.set('Sınav başarıyla oluşturuldu.');
          this.loadSummary(courseId);
        },
        error: (error) => {
          this.errorMessage.set(error?.error?.message ?? 'Sınav oluşturulamadı.');
          this.saving.set(false);
        },
        complete: () => this.saving.set(false),
      });
  }

  getSeverity(difficulty: string): 'success' | 'info' | 'warn' | 'danger' | 'secondary' {
    if (difficulty === 'Easy') {
      return 'success';
    }

    if (difficulty === 'Medium') {
      return 'info';
    }

    if (difficulty === 'Hard') {
      return 'danger';
    }

    return 'secondary';
  }

  private loadSummary(courseId: string): void {
    this.summaryLoading.set(true);
    this.teacherService.getQuestionPoolSummary(courseId).subscribe({
      next: (summary) => this.summary.set(summary),
      error: () => {
        this.errorMessage.set('Havuz özeti yüklenemedi.');
        this.summaryLoading.set(false);
      },
      complete: () => this.summaryLoading.set(false),
    });
  }

  private validateForm(): string | null {
    if (!this.selectedCourseId()) {
      return 'Ders seçimi zorunludur.';
    }

    if (!this.title().trim()) {
      return 'Sınav başlığı zorunludur.';
    }

    if (!this.startDate() || Number.isNaN(new Date(this.startDate()).getTime())) {
      return 'Başlangıç tarihi geçerli olmalıdır.';
    }

    if (!this.endDate() || Number.isNaN(new Date(this.endDate()).getTime())) {
      return 'Bitiş tarihi geçerli olmalıdır.';
    }

    if (new Date(this.endDate()) <= new Date(this.startDate())) {
      return 'Bitiş tarihi başlangıçtan sonra olmalıdır.';
    }

    if (Number(this.durationMinutes()) < 1) {
      return 'Süre en az 1 dakika olmalıdır.';
    }

    if (!this.questionSourceDifficulty()) {
      return 'Havuz seçimi zorunludur.';
    }

    if (Number(this.questionCount()) < 1) {
      return 'Soru sayısı en az 1 olmalıdır.';
    }

    return null;
  }

  private formatLocalDateTime(value: string): string {
    const date = new Date(value);
    const pad = (n: number) => n.toString().padStart(2, '0');

    return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}T${pad(date.getHours())}:${pad(date.getMinutes())}:00`;
  }
}
