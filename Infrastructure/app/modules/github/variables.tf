
variable "environment" {
  type = string

  validation {
    condition     = contains(["Development", "Staging", "Production"], var.environment)
    error_message = "Use Development, Staging or Production."
  }
}

variable "github_repo" {
  description = "Repository name only, without the owner"
  type        = string
}

variable "github_vars" {
  description = "Variables to create in the GitHub environment"
  type        = map(string)
}

variable "deploy_role_arn" {
  type      = string
  sensitive = true
}


variable "github_reviewers_ids" {
  type = list(string)
}

variable "deploy_delay" {
  description = "Wait time in minutes before deployment"
  type        = number
  default     = 0
}

variable "restrict_deploy_branch_pattern" {
  type = string
}