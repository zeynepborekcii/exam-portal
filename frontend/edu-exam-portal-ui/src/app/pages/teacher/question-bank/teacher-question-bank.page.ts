import { DatePipe } from '@angular/common';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { CardModule } from 'primeng/card';
import { InputTextModule } from 'primeng/inputtext';
import { MessageModule } from 'primeng/message';
import { ProgressSpinnerModule } from 'primeng/progressspinner';
import { RadioButtonModule } from 'primeng/radiobutton';
import { SelectModule } from 'primeng/select';
import { TableModule } from 'primeng/table';
import { TextareaModule } from 'primeng/textarea';
import { TagModule } from 'primeng/tag';

import {
  QuestionDifficulty,
  QuestionPoolSummary,
  TeacherCourse,
  TeacherQuestion,
} from '../../../core/teacher/teacher.models';
import { TeacherService } from '../../../core/teacher/teacher.service';

interface DifficultyOption {
  label: string;
  value: QuestionDifficulty;
}

interface EditableOption {
  id: number;
  text: string;
}

@Component({
  selector: 'app-teacher-question-bank-page',
  imports: [
    FormsModule,
    ButtonModule,
    CardModule,
    DatePipe,
    InputTextModule,
    MessageModule,
    ProgressSpinnerModule,
    RadioButtonModule,
    SelectModule,
    TableModule,
    TextareaModule,
    TagModule,
  ],
  templateUrl: './teacher-question-bank.page.html',
  styleUrl: './teacher-question-bank.page.css',
})
export class TeacherQuestionBankPage implements OnInit {
  private readonly teacherService = inject(TeacherService);

  readonly courses = signal<TeacherCourse[]>([]);
  readonly questions = signal<TeacherQuestion[]>([]);
  readonly summary = signal<QuestionPoolSummary>({ easyCount: 0, mediumCount: 0, hardCount: 0, totalCount: 0 });
  readonly options = signal<EditableOption[]>([
    { id: 1, text: '' },
    { id: 2, text: '' },
  ]);

  readonly selectedCourseId = signal<string | null>(null);
  readonly selectedDifficulty = signal<QuestionDifficulty | null>(null);
  readonly questionText = signal('');
  readonly correctOptionId = signal<number | null>(null);
  readonly nextOptionId = signal(3);

  readonly initialLoading = signal(true);
  readonly questionsLoading = signal(false);
  readonly saving = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly successMessage = signal<string | null>(null);

  readonly difficultyOptions: DifficultyOption[] = [
    { label: 'Kolay', value: 'Easy' },
    { label: 'Orta', value: 'Medium' },
    { label: 'Zor', value: 'Hard' },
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
          this.loadQuestionData(courses[0].id, this.selectedDifficulty());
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
    this.successMessage.set(null);
    this.errorMessage.set(null);
    this.questions.set([]);
    this.summary.set({ easyCount: 0, mediumCount: 0, hardCount: 0, totalCount: 0 });

    if (courseId) {
      this.loadQuestionData(courseId, this.selectedDifficulty());
    }
  }

  onDifficultyChange(difficulty: QuestionDifficulty | null): void {
    this.selectedDifficulty.set(difficulty);
    const courseId = this.selectedCourseId();
    if (courseId) {
      this.loadQuestions(courseId, difficulty);
    }
  }

  addOption(): void {
    const id = this.nextOptionId();
    this.options.update((options) => [...options, { id, text: '' }]);
    this.nextOptionId.set(id + 1);
  }

  removeOption(id: number): void {
    if (this.options().length <= 2) {
      return;
    }

    this.options.update((options) => options.filter((option) => option.id !== id));
    if (this.correctOptionId() === id) {
      this.correctOptionId.set(null);
    }
  }

  updateOptionText(id: number, text: string): void {
    this.options.update((options) =>
      options.map((option) => (option.id === id ? { ...option, text } : option)),
    );
  }

  getCorrectOptionText(question: TeacherQuestion): string {
    return question.options.find((option) => option.isCorrect)?.text ?? '-';
  }

  saveQuestion(): void {
    const courseId = this.selectedCourseId();
    const difficulty = this.selectedDifficulty();
    const text = this.questionText().trim();
    const cleanOptions = this.options()
      .map((option) => ({ ...option, text: option.text.trim() }))
      .filter((option) => option.text.length > 0);
    const correctOptionId = this.correctOptionId();

    this.errorMessage.set(null);
    this.successMessage.set(null);

    if (!courseId) {
      this.errorMessage.set('Ders seçimi zorunludur.');
      return;
    }

    if (!difficulty) {
      this.errorMessage.set('Zorluk seviyesi seçimi zorunludur.');
      return;
    }

    if (!text) {
      this.errorMessage.set('Soru metni zorunludur.');
      return;
    }

    if (cleanOptions.length < 2) {
      this.errorMessage.set('En az 2 seçenek ekleyin.');
      return;
    }

    if (!correctOptionId || !cleanOptions.some((option) => option.id === correctOptionId)) {
      this.errorMessage.set('Doğru cevabı seçin.');
      return;
    }

    this.saving.set(true);

    this.teacherService
      .createQuestion({
        courseId,
        difficulty,
        text,
        options: cleanOptions.map((option) => ({
          text: option.text,
          isCorrect: option.id === correctOptionId,
        })),
      })
      .subscribe({
        next: () => {
          this.resetForm();
          this.successMessage.set('Soru başarıyla kaydedildi.');
          this.loadQuestionData(courseId, this.selectedDifficulty());
        },
        error: (error) => {
          this.errorMessage.set(error?.error?.message ?? 'Soru kaydedilemedi.');
          this.saving.set(false);
        },
        complete: () => this.saving.set(false),
      });
  }

  private loadQuestionData(courseId: string, difficulty: QuestionDifficulty | null): void {
    this.loadQuestions(courseId, difficulty);
    this.loadSummary(courseId);
  }

  private loadQuestions(courseId: string, difficulty: QuestionDifficulty | null): void {
    this.questionsLoading.set(true);
    this.errorMessage.set(null);

    this.teacherService.getQuestions(courseId, difficulty).subscribe({
      next: (questions) => this.questions.set(questions),
      error: () => {
        this.errorMessage.set('Soru listesi yüklenemedi.');
        this.questionsLoading.set(false);
      },
      complete: () => this.questionsLoading.set(false),
    });
  }

  private loadSummary(courseId: string): void {
    this.teacherService.getQuestionPoolSummary(courseId).subscribe({
      next: (summary) => this.summary.set(summary),
      error: () => this.errorMessage.set('Havuz özeti yüklenemedi.'),
    });
  }

  private resetForm(): void {
    this.questionText.set('');
    this.correctOptionId.set(null);
    this.options.set([
      { id: 1, text: '' },
      { id: 2, text: '' },
    ]);
    this.nextOptionId.set(3);
  }
}
