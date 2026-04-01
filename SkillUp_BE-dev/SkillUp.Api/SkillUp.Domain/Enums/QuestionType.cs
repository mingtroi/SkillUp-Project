namespace SkillUp.Domain.Enums
{
    /// <summary>
    /// Types of quiz questions
    /// </summary>
    public enum QuestionType
    {
        /// <summary>
        /// Single choice question (radio buttons, only 1 answer correct)
        /// </summary>
        SingleChoice = 0,

        /// <summary>
        /// Multiple choice question (checkboxes, multiple answers correct)
        /// </summary>
        MultipleChoice = 1,

        /// <summary>
        /// True/False question
        /// </summary>
        TrueFalse = 2,

        /// <summary>
        /// Text/Essay question (open-ended answer)
        /// </summary>
        Text = 3
    }
}
