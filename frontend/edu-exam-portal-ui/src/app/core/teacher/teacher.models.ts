export interface TeacherDashboard {
  totalCourseCount: number;
  totalQuestionCount: number;
  totalExamCount: number;
  publishedExamCount: number;
}

export interface TeacherCourse {
  id: string;
  name: string;
  code: string;
  description: string;
}

export type QuestionDifficulty = 'Easy' | 'Medium' | 'Hard';
export type QuestionSourceDifficulty = QuestionDifficulty | 'Mixed';

export interface TeacherQuestionOption {
  id: string;
  text: string;
  isCorrect: boolean;
}

export interface TeacherQuestion {
  id: string;
  courseId: string;
  courseName: string;
  courseCode: string;
  text: string;
  difficulty: QuestionDifficulty;
  difficultyDisplayName: string;
  isActive: boolean;
  createdAt: string;
  options: TeacherQuestionOption[];
}

export interface CreateTeacherQuestionOption {
  text: string;
  isCorrect: boolean;
}

export interface CreateTeacherQuestionRequest {
  courseId: string;
  difficulty: QuestionDifficulty;
  text: string;
  options: CreateTeacherQuestionOption[];
}

export interface QuestionPoolSummary {
  easyCount: number;
  mediumCount: number;
  hardCount: number;
  totalCount: number;
}

export interface GenerateExamFromPoolRequest {
  courseId: string;
  title: string;
  description: string;
  startDate: string;
  endDate: string;
  durationMinutes: number;
  questionSourceDifficulty: QuestionSourceDifficulty;
  questionCount: number;
}

export interface GeneratedExamQuestion {
  questionId: string;
  text: string;
  difficulty: QuestionDifficulty;
  difficultyDisplayName: string;
  orderNo: number;
}

export interface GenerateExamFromPoolResponse {
  examId: string;
  title: string;
  totalQuestionCount: number;
  easyQuestionCount: number;
  mediumQuestionCount: number;
  hardQuestionCount: number;
  selectedQuestions: GeneratedExamQuestion[];
}

export interface TeacherExamList {
  id: string;
  courseId: string;
  courseName: string;
  courseCode: string;
  title: string;
  startDate: string;
  endDate: string;
  durationMinutes: number;
  isPublished: boolean;
  questionCount: number;
}

export interface TeacherExamDetail extends Omit<TeacherExamList, 'questionCount'> {
  description: string;
  easyQuestionCount: number;
  mediumQuestionCount: number;
  hardQuestionCount: number;
  totalQuestionCount: number;
  questions: GeneratedExamQuestion[];
}

export interface TeacherResult {
  studentExamId: string;
  examId: string;
  examTitle: string;
  courseName: string;
  studentFullName: string;
  studentEmail: string;
  totalQuestionCount: number;
  correctCount: number;
  wrongCount: number;
  blankCount: number;
  score: number;
  submittedAt: string;
}

export interface TeacherResultDetail extends Omit<TeacherResult, 'examId'> {
  questions: TeacherResultQuestion[];
}

export interface TeacherResultQuestion {
  questionText: string;
  selectedOptionText: string | null;
  correctOptionText: string;
  isCorrect: boolean;
  isBlank: boolean;
}
