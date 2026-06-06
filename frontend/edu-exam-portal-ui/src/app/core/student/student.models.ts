export type StudentExamStatus =
  | 'NotStarted'
  | 'InProgress'
  | 'Submitted'
  | 'NotOpenYet'
  | 'WaitingRoomOpen'
  | 'Closed';
export type StudentResultQuestionStatus = 'Correct' | 'Wrong' | 'Blank';

export interface StudentDashboard {
  totalCourseCount: number;
  publishedExamCount: number;
  publishedResultCount: number;
}

export interface StudentCourse {
  id: string;
  name: string;
  code: string;
  description: string;
  assignedAt: string;
}

export interface StudentExam {
  id: string;
  courseId: string;
  courseName: string;
  courseCode: string;
  title: string;
  description: string;
  startDate: string;
  endDate: string;
  durationMinutes: number;
  questionCount: number;
  studentExamId: string | null;
  status: StudentExamStatus;
  canEnterWaitingRoom: boolean;
  canStartExam: boolean;
  canContinueExam: boolean;
  canViewResult: boolean;
  secondsUntilStart: number;
}

export interface StudentExamDetail {
  studentExamId: string | null;
  examId: string;
  courseId: string;
  courseName: string;
  courseCode: string;
  title: string;
  description: string;
  startDate: string;
  endDate: string;
  durationMinutes: number;
  questionCount: number;
  status: StudentExamStatus;
  canEnterWaitingRoom: boolean;
  canStartExam: boolean;
  canContinueExam: boolean;
  canViewResult: boolean;
  secondsUntilStart: number;
  startedAt: string | null;
  actualExpireAt: string | null;
  remainingSeconds: number;
  isDurationShortened: boolean;
  questions: StudentExamQuestion[];
  existingAnswers: StudentExistingAnswer[];
}

export interface StudentExamSession extends Omit<StudentExamDetail, 'studentExamId' | 'questionCount'> {
  studentExamId: string;
  totalQuestionCount: number;
  startedAt: string;
  actualExpireAt: string;
  status: 'InProgress';
}

export interface StudentExamQuestion {
  questionId: string;
  text: string;
  orderNo: number;
  options: StudentExamQuestionOption[];
}

export interface StudentExamQuestionOption {
  optionId: string;
  text: string;
}

export interface StudentExistingAnswer {
  questionId: string;
  selectedOptionId: string;
}

export interface SaveStudentAnswerRequest {
  questionId: string;
  selectedOptionId: string;
}

export interface StudentAnswerResponse {
  success: boolean;
  answeredQuestionCount: number;
  totalQuestionCount: number;
}

export interface StudentResult {
  studentExamId: string;
  examTitle: string;
  courseName: string;
  totalQuestionCount: number;
  correctCount: number;
  wrongCount: number;
  blankCount: number;
  score: number;
  submittedAt: string;
}

export interface StudentResultDetail extends StudentResult {
  questions: StudentResultQuestion[];
}

export interface StudentResultQuestion {
  questionId: string;
  text: string;
  selectedOptionId: string | null;
  selectedOptionText: string | null;
  correctOptionId: string;
  correctOptionText: string;
  status: StudentResultQuestionStatus;
  orderNo: number;
}
