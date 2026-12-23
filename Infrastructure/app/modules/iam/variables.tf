variable "project_name" {
  type = string
}


variable "environment" {
  type = string

  validation {
    condition     = contains(["Development", "Staging", "Production"], var.environment)
    error_message = "Use Development, Staging or Production."
  }
}

variable "region" {
  type = string
}


variable "trust_account_id" {
  type = string
}


variable "ecr_repository_ARN" {
  type = string
}

variable "secret_ARN" {
  type = string
}


variable "appConfigApplicationId" {
  type = string
}

variable "appConfigEnvironmentId" {
  type = string
}

variable "appConfigProfileId" {
  type = string
}

variable "resource_region" {
  type = string
}

variable "resource_account_id" {
  type = string
}