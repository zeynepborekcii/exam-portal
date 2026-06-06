import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';

import {
  CreateTeacherQuestionRequest,
  GenerateExamFromPoolRequest,
  GenerateExamFromPoolResponse,
  QuestionDifficulty,
  QuestionPoolSummary,
  TeacherCourse,
  TeacherDashboard,
  TeacherExamDetail,
  TeacherExamList,
  TeacherQuestion,
  TeacherResult,
  TeacherResultDetail,
} from './teacher.models';

@Injectable({ providedIn: 'root' })
export class TeacherService {
  constructor(private readonly http: HttpClient) {}

  getDashboard(): Observable<TeacherDashboard> {
    return this.http.get<TeacherDashboard>('/api/teacher/dashboard');
  }

  getCourses(): Observable<TeacherCourse[]> {
    return this.http.get<TeacherCourse[]>('/api/teacher/courses');
  }

  getQuestions(courseId?: string | null, difficulty?: QuestionDifficulty | null): Observable<TeacherQuestion[]> {
    const params: Record<string, string> = {};
    if (courseId) {
      params['courseId'] = courseId;
    }
    if (difficulty) {
      params['difficulty'] = difficulty;
    }

    return this.http.get<TeacherQuestion[]>('/api/teacher/questions', { params });
  }

  createQuestion(request: CreateTeacherQuestionRequest): Observable<TeacherQuestion> {
    return this.http.post<TeacherQuestion>('/api/teacher/questions', request);
  }

  getQuestionPoolSummary(courseId: string): Observable<QuestionPoolSummary> {
    return this.http.get<QuestionPoolSummary>('/api/teacher/question-pool-summary', {
      params: { courseId },
    });
  }

  generateExamFromPool(request: GenerateExamFromPoolRequest): Observable<GenerateExamFromPoolResponse> {
    return this.http.post<GenerateExamFromPoolResponse>('/api/teacher/exams/generate-from-pool', request);
  }

  getExams(): Observable<TeacherExamList[]> {
    return this.http.get<TeacherExamList[]>('/api/teacher/exams');
  }

  getExamDetail(examId: string): Observable<TeacherExamDetail> {
    return this.http.get<TeacherExamDetail>(`/api/teacher/exams/${examId}`);
  }

  getExam(examId: string): Observable<TeacherExamDetail> {
    return this.getExamDetail(examId);
  }

  downloadExamPdf(examId: string): Observable<Blob> {
    return this.http.get(`/api/teacher/exams/${examId}/pdf`, {
      responseType: 'blob',
    });
  }

  publishExam(examId: string): Observable<void> {
    return this.http.post<void>(`/api/teacher/exams/${examId}/publish`, {});
  }

  unpublishExam(examId: string): Observable<void> {
    return this.http.post<void>(`/api/teacher/exams/${examId}/unpublish`, {});
  }

  getResults(): Observable<TeacherResult[]> {
    return this.http.get<TeacherResult[]>('/api/teacher/results');
  }

  getExamResults(examId: string): Observable<TeacherResult[]> {
    return this.http.get<TeacherResult[]>(`/api/teacher/exams/${examId}/results`);
  }

  getResultDetail(studentExamId: string): Observable<TeacherResultDetail> {
    return this.http.get<TeacherResultDetail>(`/api/teacher/results/${studentExamId}`);
  }
}
