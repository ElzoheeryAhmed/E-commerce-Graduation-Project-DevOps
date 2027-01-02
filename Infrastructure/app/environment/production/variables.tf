variable "region" {
  type = string
}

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

variable "access_key" {
  type = string
}

variable "secret_key" {
  type = string
}

# Network module variables 
variable "vpc_cidr" {
  type = string
}

variable "no_availability_zones" {
  type = number

  validation {
    condition     = var.no_availability_zones >= 2
    error_message = "Use at least 2 availability zones."
  }
}

variable "db_port" {
  type = number
}

variable "services_endpoint" {
  type = set(string)
}

# database module variable
variable "db_identifier" {
  type = string
}

variable "db_snapshot_identifier" {
  type = string
}

variable "db_automatedbackup_retention_period" {
  type = number
}

variable "db_ondel_delete_backup" {
  type = bool
}
variable "db_ondel_skip_finalsnapshot" {
  type = bool
}

variable "db_allocated_storage" {
  type = number
}

variable "db_storage_type" {
  type = string
}

variable "db_storage_encrypted" {
  type = bool
}

variable "db_password" {
  type      = string
  sensitive = true
}

variable "db_username" {
  type = string
}

variable "db_engine" {
  type = string
}

variable "db_version" {
  type = string
}

variable "db_inst_class" {
  type = string
}

variable "db_publicity" {
  type = bool
}

variable "db_multi_az" {
  type = bool
}




###### Compute module variable

variable "task_cpu" {
  type = number
}

variable "task_memory" {
  type = number
}


variable "task_count" {
  type = number
}
variable "task_publicity" {
  type = bool
}


# Tasks autoscaling parameters
variable "autoscaling_min_capacity" {
  type = number
}
variable "autoscaling_max_capacity" {
  type = number
}
variable "target_Cpu_percent" {
  type = number
}
variable "scale_out_cooldown" {
  type = number
}
variable "scale_in_cooldown" {
  type = number
}

#Load Balance variables

variable "tg_protocol" {
  type = string
}


variable "routes" {
  type = map(number) # listener port => container port
}

variable "alb_listen_protocol" {
  type = string
}

variable "alb_healthcheck_path" {
  type = string
}

variable "alb_healthcheck_statuscode" {
  type = string
}


#### IAM ######


variable "trust_account_id" {
  type = string
}

variable "resource_region" {
  type = string
}

variable "resource_account_id" {
  type = string
}


####### GitHub ##############

variable "github_owner" {
  description = "GitHub user or organization that owns the repository"
  type        = string
}

variable "github_repo" {
  description = "Repository name only, without the owner"
  type        = string
}

variable "github_repo_id" {
  type = string
}

variable "github_owner_id" {
  type = string
}

variable "ready_endpoint" {
  type = string
}


variable "github_reviewers_ids" {
  description = "Numeric GitHub user IDs, up to 6"
  type        = list(number)
  default     = []

  validation {
    condition     = length(var.github_reviewers_ids) <= 6
    error_message = "GitHub allows at most 6 reviewers."
  }
}
variable "deploy_delay" {
  description = "Wait time in minutes before deployment"
  type        = number
  default     = 0
}

variable "restrict_deploy_branch_pattern" {
  type = string
}
